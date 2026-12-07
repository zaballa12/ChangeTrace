using ChangeTrace.Api.Api.ErrorHandling;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Integrations.AI;
using ChangeTrace.Api.Integrations.AI.Cli;
using ChangeTrace.Api.Integrations.AI.Embeddings;
using ChangeTrace.Api.Integrations.Git;
using ChangeTrace.Api.Integrations.GitHub;
using ChangeTrace.Api.Services.Commits;
using ChangeTrace.Api.Services.Dashboard;
using ChangeTrace.Api.Services.Decisions;
using ChangeTrace.Api.Services.History;
using ChangeTrace.Api.Services.Releases;
using ChangeTrace.Api.Services.Repositories;
using ChangeTrace.Api.Workers;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;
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

// excecoes dos services (regra violada, registro inexistente) viram 400/404
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHttpClient<IGitHubClient, GitHubClient>();
builder.Services.AddScoped<IGitWorkspace, GitWorkspace>();

builder.Services.AddScoped<ClaudeCliRunner>();
builder.Services.AddScoped<IAIProvider, ClaudeCliProvider>();
builder.Services.AddScoped<IAIProviderFactory, AIProviderFactory>();
builder.Services.AddSingleton<IEmbeddingProvider, OpenAIEmbeddingProvider>();

builder.Services.AddScoped<ICommitAnalyzer, CommitAnalyzer>();
builder.Services.AddScoped<IRepositoryMapper, RepositoryMapper>();
builder.Services.AddScoped<IContextReviewer, ContextReviewer>();
// services das telas: regras e gravacoes; os controllers so cuidam de HTTP
builder.Services.AddScoped<IRepositoryService, RepositoryService>();
builder.Services.AddScoped<IRepositoryContextService, RepositoryContextService>();
builder.Services.AddScoped<ICommitService, CommitService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IPushEventService, PushEventService>();
builder.Services.AddScoped<IHistoryImportService, HistoryImportService>();
builder.Services.AddScoped<IReleaseCommitService, ReleaseCommitService>();
builder.Services.AddScoped<IReleaseMirrorService, ReleaseMirrorService>();
builder.Services.AddScoped<IReleaseEventService, ReleaseEventService>();
builder.Services.AddScoped<IReleaseQueryService, ReleaseQueryService>();
builder.Services.AddScoped<IReleaseService, ReleaseService>();
builder.Services.AddScoped<IReleaseContentService, ReleaseContentService>();
builder.Services.AddScoped<ICommitQueueService, CommitQueueService>();
builder.Services.AddScoped<IDecisionService, DecisionService>();
builder.Services.AddScoped<IHistoryEmbeddingService, HistoryEmbeddingService>();
builder.Services.AddScoped<IHistoryService, HistoryService>();

builder.Services.AddHostedService<CommitQueueWorker>();
builder.Services.AddHostedService<RepositoryMappingWorker>();
builder.Services.AddHostedService<ReleaseContentWorker>();
builder.Services.AddHostedService<HistoryEmbeddingWorker>();

// chaves que cifram os segredos no banco: perder a pasta significa cadastrar os tokens de novo.
// ficam fora do banco de proposito, para um dump do banco nao levar segredo e chave juntos
var keysPath = builder.Configuration["DataProtection:KeysPath"]
    ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChangeTrace", "keys");

var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("ChangeTrace")
    .PersistKeysToFileSystem(new DirectoryInfo(keysPath));

if (OperatingSystem.IsWindows())
{
    dataProtection.ProtectKeysWithDpapi();
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default"), x => x.UseVector())
        // tabelas e colunas em snake_case (commit_analyses, commit_sha): no Postgres
        // dispensa aspas nas consultas, porque ele so preserva maiusculas entre aspas
        .UseSnakeCaseNamingConvention()
        // todo texto gravado sai sem espacos nas pontas, e texto em branco vira null
        .AddInterceptors(new StringNormalizationInterceptor()));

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

app.UseExceptionHandler();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
