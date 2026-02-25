using HashProcessor.Application.Interfaces;
using HashProcessor.Data.Constants;
using HashProcessor.Data.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace HashProcessor.Worker;

public class Worker : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<Worker> _logger;
    private IConnection? _connection;
    private IChannel? _channel;

    private readonly SemaphoreSlim _parallelism = new(4, 4);
    private readonly SemaphoreSlim _ackLock = new(1, 1);

    public Worker(IConfiguration configuration, IServiceScopeFactory scopeFactory, ILogger<Worker> logger)
    {
        _configuration = configuration;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Worker starts processing.");

        var host = _configuration["RabbitMQ:Host"];

        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogError("RabbitMQ:Host setting is either non existent or not valid.");
            throw new InvalidOperationException("RabbitMQ:Host is required.");
        }

        var factory = new ConnectionFactory
        {
            HostName = host,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
        };

        _connection = await factory.CreateConnectionAsync(cancellationToken);
        _logger.LogInformation("Worker connected to RabbitMQ.");

        _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

        if (_channel.IsOpen)
        {
            _logger.LogInformation("Channel created.");
        }
        else
        {
            _logger.LogError("RabbitMQ channel failed to create or is not open.");
            throw new InvalidOperationException("RabbitMQ channel error.");
        }

        await _channel.QueueDeclareAsync(
            queue: MessagingConstants.HashesQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 4, global: false, cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);

        // RabbitMQ will invoke ReceivedAsync for up to 4 deliveries (because of prefetch=4)
        // those 4 invocations will all pass the semaphore and run concurrently, the 5th one will wait
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            // limit concurrency
            await _parallelism.WaitAsync(cancellationToken);

            try
            {
                await HandleMessageAsync(eventArgs, cancellationToken);

                // serialize channel operation, channels are not thread safe
                await _ackLock.WaitAsync(cancellationToken);
                try
                {
                    await _channel!.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, cancellationToken);
                }
                finally
                {
                    _ackLock.Release();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed processing message with delivery tag = {DeliveryTag}", eventArgs.DeliveryTag);

                await _ackLock.WaitAsync(cancellationToken);
                try
                {
                    // if something fails, requeue so it can be retried
                    await _channel!.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: true, cancellationToken);
                }
                finally
                {
                    _ackLock.Release();
                }
            }
            finally
            {
                // release the slot so the next message can start
                _parallelism.Release();
            }
        };

        await _channel.BasicConsumeAsync(
            queue: MessagingConstants.HashesQueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        await Task.Delay(Timeout.Infinite, cancellationToken);
    }

    private async Task HandleMessageAsync(BasicDeliverEventArgs eventArgs, CancellationToken cancellationToken)
    {
        var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
        var hashMessage = JsonSerializer.Deserialize<HashMessage>(json);

        if (hashMessage == null)
        {
            _logger.LogError("Message Json with delivery tag {DeliveryTag} was not deserialized.", eventArgs.DeliveryTag);
            throw new InvalidOperationException("Failed to deserialize HashMessage.");
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var hashProcessingService = scope.ServiceProvider.GetRequiredService<IHashProcessingService>();

        await hashProcessingService.ProcessIncomingMessage(hashMessage, cancellationToken);

        _logger.LogInformation("Message with delivery tag {DeliveryTag} added to database.", eventArgs.DeliveryTag);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync(cancellationToken);
            await _channel.DisposeAsync();
            _logger.LogInformation("Channel disposed.");
        }

        if (_connection is not null)
        {
            await _connection.CloseAsync(cancellationToken);
            await _connection.DisposeAsync();
            _logger.LogInformation("Connection disposed.");
        }

        await base.StopAsync(cancellationToken);
    }

    public override void Dispose()
    {
        // final fallback if StopAsync was not called
        _channel?.Dispose();
        _connection?.Dispose();

        _logger.LogInformation("Connection and channel disposed.");

        base.Dispose();
    }
}
