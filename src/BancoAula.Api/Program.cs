using BancoAula.Api.Data;
using BancoAula.Api.Repositories;
using BancoAula.Api.Services;
using Microsoft.EntityFrameworkCore;
using BancoAula.Api.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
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

// registra o repositório que grava a conta no banco.
builder.Services.AddScoped<IContaRepository, ContaRepository>();

// registra o serviço que o controller usará para abrir a conta.
builder.Services.AddScoped<IContaService, ContaService>();

builder.Services.AddScoped<IMovimentacaoRepository, MovimentacaoRepository>();
builder.Services.AddScoped<IMovimentacaoService, MovimentacaoService>();
builder.Services.AddScoped<IExtratoRepository, ExtratoRepository>();
builder.Services.AddScoped<IEmprestimoRepository, EmprestimoRepository>();
builder.Services.AddScoped<IEmprestimoService, EmprestimoService>();
builder.Services.AddScoped<IExtratoService, ExtratoService>();
builder.Services.AddScoped<ICartaoRepository, CartaoRepository>();
builder.Services.AddScoped<IFaturaRepository, FaturaRepository>();
builder.Services.AddScoped<IFaturaService, FaturaService>();
builder.Services.AddScoped<ICartaoService, CartaoService>();


var app = builder.Build();

// RNF03 - Tratamento global de exceções.
app.UseMiddleware<TratamentoErrosMiddleware>();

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