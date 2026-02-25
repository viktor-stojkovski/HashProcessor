using HashProcessor.Application.Dtos;
using HashProcessor.Application.Interfaces;
using HashProcessor.Application.Mappers;
using HashProcessor.Data.Contracts;
using HashProcessor.Data.Repositories.Interfaces;
using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text;

namespace HashProcessor.Application.Services;

public class HashService : IHashService
{
    private readonly IConfiguration _configuration;
    private readonly IHashPublisher _hashPublisher;
    private readonly IHashCountRepository _hashCountRepository;

    public HashService(
        IConfiguration configuration, 
        IHashPublisher hashPublisher, 
        IHashCountRepository hashCountRepository)
    {
        _configuration = configuration;
        _hashPublisher = hashPublisher;
        _hashCountRepository = hashCountRepository;
    }

    public async Task<int> GenerateAndPublishHashes(int count, CancellationToken cancellationToken = default)
    {
        if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));

        var publishInBatches = _configuration.GetValue<bool>("HashPublishing:PublishInBatches");
        var batchSize = _configuration.GetValue<int>("HashPublishing:BatchSize");
        var degreeOfParallelism = _configuration.GetValue<int>("HashPublishing:DegreeOfParallelism");

        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var messages = new List<HashMessage>(count);

        for (int i = 0; i < count; i++)
        {
            // not a real world scenario added just for testing the grouping by date so we can have diversity in the dates
            //var date = CreateRandomFebruary2026Date();

            cancellationToken.ThrowIfCancellationRequested();

            messages.Add(new HashMessage
            {
                MessageId = Guid.NewGuid(),
                Sha1 = GenerateRandomSha1Hash(),
                Date = date
            });
        }

        // we can choose send messages one by one or the optional feature send messages in batches
        if (publishInBatches)
        {
            await _hashPublisher.PublishBatchesInParallelAsync(messages, batchSize, degreeOfParallelism, cancellationToken);
        }
        else
        {
            foreach (var message in messages)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await _hashPublisher.PublishMessage(message, cancellationToken);
            }
        }

        return count;
    }

    public async Task<IReadOnlyList<HashCountByDateDto>> GetCountsByDateAsync()
    {
        var hashCounts = await _hashCountRepository.GetAllAsync();
        return hashCounts.ToDtoModels();
    }

    private static string GenerateRandomSha1Hash()
    {
        // generate 20 random bytes (160 bits for SHA1)
        byte[] randomBytes = new byte[20];
        RandomNumberGenerator.Fill(randomBytes);

        // convert bytes to hexadecimal string
        var sb = new StringBuilder();

        foreach (byte b in randomBytes)
        {
            sb.Append(b.ToString("x2")); // format to lowercase
        }

        return sb.ToString();
    }

    private static DateOnly CreateRandomFebruary2026Date()
    {
        var start = new DateTime(2026, 2, 1);
        var daysInMonth = DateTime.DaysInMonth(2026, 2);

        var randomDayOffset = Random.Shared.Next(0, daysInMonth);
        var randomDate = start.AddDays(randomDayOffset);

        return DateOnly.FromDateTime(randomDate);
    }
}
