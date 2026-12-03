using BancoAula.Api.Data;
using Microsoft.EntityFrameworkCore;
using BancoAula.Api.Repositories;
using BancoAula.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
var connectionString = builder.Configuration.GetConnectionString("Padrao")
    ?? throw new InvalidOperationException(
        "Configure a conexão 'Padrao' do SQL Server.");

builder.Services.AddDbContext<BancoContext>(options =>
    options.UseSqlServer(connectionString));
    builder.Services.AddScoped<IAgenciaRepository, AgenciaRepository>();
    builder.Services.AddScoped<IAgenciaService, AgenciaService>();
    builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
    builder.Services.AddScoped<IClienteService, ClienteService>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
     app.MapOpenApi();

    app.UseSwaggerUi(options =>
    {
        options.DocumentPath = "/openapi/v1.json";
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
