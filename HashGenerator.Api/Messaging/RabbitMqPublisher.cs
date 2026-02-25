using HashProcessor.Application.Interfaces;
using HashProcessor.Data.Constants;
using HashProcessor.Data.Contracts;
using RabbitMQ.Client;
using System.Text.Json;

namespace HashGenerator.Api.Messaging;

// this is singleton class, one connection per app, holds connection, shares channel for single message by message, locking mechanism
public class RabbitMqPublisher : IHashPublisher, IAsyncDisposable
{
    private readonly IConfiguration _configuration;
    private IConnection? _connection;
    private IChannel? _sharedChannel;

    private readonly SemaphoreSlim _initLock = new(1, 1);
    private readonly SemaphoreSlim _sharedPublishLock = new(1, 1);

    private bool _disposed;

    public RabbitMqPublisher(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task PublishMessage(HashMessage message, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await EnsureInitialized(ct);

        var body = JsonSerializer.SerializeToUtf8Bytes(message);

        // the channel is shared and channels are not thread safe, we use lock for concurrency
        await _sharedPublishLock.WaitAsync(ct);

        try
        {
            await _sharedChannel!.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: MessagingConstants.HashesQueueName,
                mandatory: false,
                body: body,
                basicProperties: CreateBasicProperties(),
                cancellationToken: ct);
        }
        finally
        {
            _sharedPublishLock.Release();
        }
    }

    public async Task PublishBatchesInParallelAsync(IReadOnlyList<HashMessage> messages, int batchSize, int degreeOfParallelism, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (messages is null) throw new ArgumentNullException(nameof(messages));
        if (batchSize <= 0) throw new ArgumentOutOfRangeException(nameof(batchSize));
        if (degreeOfParallelism <= 0) throw new ArgumentOutOfRangeException(nameof(degreeOfParallelism));

        await EnsureInitialized(ct);

        using var throttler = new SemaphoreSlim(degreeOfParallelism, degreeOfParallelism);

        var tasks = new List<Task>();

        for (int start = 0; start < messages.Count; start += batchSize)
        {
            var startPosition = start;
            var count = Math.Min(batchSize, messages.Count - startPosition);

            await throttler.WaitAsync(ct);

            tasks.Add(RunBatchAsync(startPosition, count));
        }

        await Task.WhenAll(tasks);

        async Task RunBatchAsync(int startPosition, int count)
        {
            try
            {
                await PublishBatchWithOwnChannelAsync(messages, startPosition, count, ct);
            }
            finally
            {
                throttler.Release();
            }
        }
    }

    private async Task EnsureInitialized(CancellationToken ct)
    {
        // first check is needed because we do not want each message to wait for lock if connection and channel are not initialized
        if (_connection is not null && _sharedChannel is not null)
            return;

        await _initLock.WaitAsync(ct);

        try
        {
            // second check is needed because while waiting for the lock, other thread may have already created connection and channel
            if (_connection is not null && _sharedChannel is not null)
                return;

            var host = _configuration["RabbitMQ:Host"];

            if (string.IsNullOrWhiteSpace(host))
                throw new InvalidOperationException("RabbitMQ:Host is required.");

            var factory = new ConnectionFactory
            {
                HostName = host,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
            };

            _connection = await factory.CreateConnectionAsync(ct);
            _sharedChannel = await _connection.CreateChannelAsync(cancellationToken: ct);

            // declare queue once for the shared channel
            await _sharedChannel.QueueDeclareAsync(
                queue: MessagingConstants.HashesQueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: ct);
        }
        finally
        {
            _initLock.Release();
        }
    }

    private async Task PublishBatchWithOwnChannelAsync(IReadOnlyList<HashMessage> messages, int start, int count, CancellationToken ct)
    {
        // because we want the async batch publish to be threadsafe we use new channel for each batch
        await using var channel = await _connection!.CreateChannelAsync(cancellationToken: ct);

        await channel.QueueDeclareAsync(
            queue: MessagingConstants.HashesQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: ct);

        var properties = CreateBasicProperties();

        for (int i = start; i < start + count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var body = JsonSerializer.SerializeToUtf8Bytes(messages[i]);

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: MessagingConstants.HashesQueueName,
                mandatory: false,
                body: body,
                basicProperties: properties,
                cancellationToken: ct);
        }
    }

    private static BasicProperties CreateBasicProperties()
    {
        return new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json"
        };
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;

        // ensure no one is initializing or publishing while disposing
        await _initLock.WaitAsync();
        await _sharedPublishLock.WaitAsync();

        try
        {
            if (_sharedChannel is not null)
            {
                await _sharedChannel.CloseAsync();
                await _sharedChannel.DisposeAsync();
            }

            if (_connection is not null)
            {
                await _connection.CloseAsync();
                await _connection.DisposeAsync();
            }
        }
        finally
        {
            _sharedPublishLock.Release();
            _initLock.Release();
        }
    }
}
