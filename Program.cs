using AgenteDocumentacao.Data;
using AgenteDocumentacao.Integrations.GitHub;
using AgenteDocumentacao.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddScoped<ISettingsService, SettingsService>();

builder.Services.AddHttpClient<IGitHubClient, GitHubClient>();

builder.Services.AddScoped<ICommitProcessor, CommitProcessor>();

builder.Services.AddHostedService<CommitProcessorService>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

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
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
