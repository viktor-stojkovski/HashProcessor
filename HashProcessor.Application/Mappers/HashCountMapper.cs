using HashProcessor.Application.Dtos;
using HashProcessor.Data.Entities;

namespace HashProcessor.Application.Mappers;

public static class HashCountMapper
{
    public static IReadOnlyList<HashCountByDateDto> ToDtoModels(this IEnumerable<HashCount> hashCounts)
    {
        var hashCountsDtos = hashCounts.Select(x => x.ToDtoModel()).ToList();
        return hashCountsDtos;
    }

    public static HashCountByDateDto ToDtoModel(this HashCount hashCount)
    {
        var hashCountDto = new HashCountByDateDto
        {
            Date = hashCount.Date.ToString("yyyy-MM-dd"),
            Count = hashCount.Count
        };

        return hashCountDto;
    }
}
