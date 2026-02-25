using HashProcessor.Data.Repositories.Implementations;
using HashProcessor.Data.Repositories.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace HashProcessor.Data.Repositories;

public static class RepositoriesInitializer
{
    public static void Initialize(IServiceCollection services)
    {
        services.AddScoped<IHashEntryRepository, HashEntryRepository>();
        services.AddScoped<IHashCountRepository, HashCountRepository>();
    }
}
