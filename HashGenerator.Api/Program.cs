using HashGenerator.Api.Messaging;
using HashProcessor.Application;
using HashProcessor.Application.Interfaces;
using HashProcessor.Data;
using HashProcessor.Data.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// register the db context
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(opt => 
    opt.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString), mySql => mySql.MigrationsAssembly("HashProcessor.Data")));

RepositoriesInitializer.Initialize(builder.Services);
ServicesInitializer.InitializeApiServices(builder.Services);

builder.Services.AddSingleton<IHashPublisher, RabbitMqPublisher>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();
app.Run();
