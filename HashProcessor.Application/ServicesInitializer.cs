using HashProcessor.Application.Interfaces;
using HashProcessor.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HashProcessor.Application;

public static class ServicesInitializer
{
    public static void InitializeApiServices(IServiceCollection services)
    {
        services.AddScoped<IHashService, HashService>();
    }

    public static void InitializeWorkerServices(IServiceCollection services)
    {
        services.AddScoped<IHashProcessingService, HashProcessingService>();
    }
}
