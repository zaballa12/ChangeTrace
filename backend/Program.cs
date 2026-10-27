using AgenteDocumentacao.Data;
using AgenteDocumentacao.Integrations.AI;
using AgenteDocumentacao.Integrations.AI.Cli;
using AgenteDocumentacao.Integrations.Git;
using AgenteDocumentacao.Integrations.GitHub;
using AgenteDocumentacao.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    // enums viram texto no JSON: "High" em vez de 2
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddHttpClient<IGitHubClient, GitHubClient>();
builder.Services.AddScoped<IGitWorkspace, GitWorkspace>();

builder.Services.AddScoped<ClaudeCliRunner>();
builder.Services.AddScoped<IAIProvider, ClaudeCliProvider>();
builder.Services.AddScoped<IAIProviderFactory, AIProviderFactory>();

builder.Services.AddScoped<ICommitAnalyzer, CommitAnalyzer>();
builder.Services.AddScoped<ClaudeRepositoryMapper>();
builder.Services.AddScoped<IRepositoryMapper, RepositoryMapper>();

builder.Services.AddHostedService<CommitQueueWorker>();
builder.Services.AddSingleton<RepositoryMappingQueue>();
builder.Services.AddHostedService<RepositoryMappingWorker>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default"))
        // tabelas e colunas em snake_case (commit_analyses, commit_sha): no Postgres
        // dispensa aspas nas consultas, porque ele so preserva maiusculas entre aspas
        .UseSnakeCaseNamingConvention());

var app = builder.Build();

// cria o banco se nao existir e aplica as migrations pendentes
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // documentacao da API em /scalar
    app.MapScalarApiReference(options => options.WithTitle("ChangeTrace API"));
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
