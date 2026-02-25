using HashProcessor.Application;
using HashProcessor.Data;
using HashProcessor.Data.Repositories;
using HashProcessor.Worker;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

// register the db context
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(opt => 
    opt.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString), mySql => mySql.MigrationsAssembly("HashProcessor.Data")));

RepositoriesInitializer.Initialize(builder.Services);
ServicesInitializer.InitializeWorkerServices(builder.Services);

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
