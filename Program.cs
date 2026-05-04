using ModelContextProtocol.AspNetCore;
using StandaloneMcpServer.Tools;
using Microsoft.EntityFrameworkCore;
using IlkProjem.DAL.Data;
using IlkProjem.BLL.Services;
using IlkProjem.DAL.Repositories;
using IlkProjem.BLL.Interfaces;
using IlkProjem.DAL.Interfaces;
using IlkProjem.Core.Interfaces;
using IlkProjem.DAL.Interceptors;
using DotNetEnv;
using Google.Cloud.Storage.V1;
using Google.Apis.Auth.OAuth2;
using FluentValidation;
using IlkProjem.BLL.ValidationRules.FluentValidation.CustomerDtoValidators;
using StandaloneMcpServer.Middlewares;
using StandaloneMcpServer.Helpers;

// --- 0. .ENV LOAD (safe — won't crash if file missing) ---
try { DotNetEnv.Env.TraversePath().Load(); }
catch { Console.WriteLine("[ENV INFO]: No .env file found, using system environment variables."); }

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();

// --- TEMEL SERVİSLER ---
builder.Services.AddOpenApi();
builder.Services.AddSignalR();
builder.Services.AddHttpContextAccessor();
builder.Services.AddLocalization();
builder.Services.AddHybridCache();

// --- DB (Render postgres:// URL uyumlu) ---
var configDb = builder.Configuration.GetConnectionString("DefaultConnection");
var envDb = Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? Environment.GetEnvironmentVariable("DATABASE_PRIVATE_URL");

string rawConnection = !string.IsNullOrWhiteSpace(configDb) ? configDb : (envDb ?? "");
string connectionString = rawConnection;

if (!string.IsNullOrEmpty(rawConnection) && rawConnection.StartsWith("postgres"))
{
    var databaseUri = new Uri(rawConnection);
    var userInfo = databaseUri.UserInfo.Split(':');
    connectionString = $"Host={databaseUri.Host};Port={databaseUri.Port};Database={databaseUri.AbsolutePath.TrimStart('/')};Username={userInfo[0]};Password={userInfo[1]};SSL Mode=Prefer;Trust Server Certificate=true;";
}

// --- DI KAYITLARI ---
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<AuditSaveChangesInterceptor>();
builder.Services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(connectionString));
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ICarRepository, CarRepository>();
builder.Services.AddScoped<ICarService, CarService>();
builder.Services.AddScoped<IHouseRepository, HouseRepository>();
builder.Services.AddScoped<IHouseService, HouseService>();
builder.Services.AddScoped<IFilesRepository, FilesRepository>();
builder.Services.AddScoped<IFilesService, FilesService>();
builder.Services.AddScoped<ICalculatorService, CalculatorService>();
builder.Services.AddValidatorsFromAssemblyContaining<CustomerCreateDtoValidator>();

// --- GCP STORAGE CLIENT (Render uyumlu — inline JSON credential) ---
builder.Services.AddSingleton<StorageClient>(sp =>
{
    var gcpCredJson = Environment.GetEnvironmentVariable("GCP_CREDENTIALS_JSON");
    if (!string.IsNullOrWhiteSpace(gcpCredJson))
    {
        var credential = GoogleCredential.FromJson(gcpCredJson);
        Console.WriteLine("[GCP SUCCESS]: Service Account credential loaded from GCP_CREDENTIALS_JSON.");
        return StorageClient.Create(credential);
    }

    // Local dev: Application Default Credentials (gcloud auth application-default login)
    Console.WriteLine("[GCP INFO]: Using Application Default Credentials (local dev).");
    return StorageClient.Create();
});

// --- CORS ---
builder.Services.AddCors(options => {
    options.AddPolicy("McpPolicy", policy => {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

// --- MCP (v1.x — Streamable HTTP + Legacy SSE for Inspector) ---
builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.EnableLegacySse = true;
    })
    .WithToolsFromAssembly(typeof(Program).Assembly);

// -------------------------------------------------------------------
var app = builder.Build();
// -------------------------------------------------------------------

app.Use(async (context, next) => {
    Console.WriteLine($"[ISTEK]: {context.Request.Method} {context.Request.Path}");
    await next();
    if (context.Response.StatusCode >= 400)
        Console.WriteLine($"[HATA]: {context.Response.StatusCode} → {context.Request.Path}");
});

app.UseCors("McpPolicy");

app.MapMcp();  // → /mcp (Streamable HTTP) + /sse (Legacy SSE)

app.MapGet("/health", () => "MCP Server is running.");

// --- STARTUP BANNER ---
BannerHelper.PrintLogo();

var port = Environment.GetEnvironmentVariable("PORT") ?? "9090";
Console.WriteLine("--------------------------------------------------");
Console.WriteLine($"Sunucu {port} portunda ayağa kalktı.");
Console.WriteLine($"Streamable HTTP: http://localhost:{port}/mcp");
Console.WriteLine($"Legacy SSE:      http://localhost:{port}/sse");
Console.WriteLine($"Health:          http://localhost:{port}/health");
Console.WriteLine("--------------------------------------------------");

app.Run($"http://0.0.0.0:{port}");