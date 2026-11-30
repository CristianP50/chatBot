using System.Net.Http.Headers;
using Azure.Data.Tables;
using Azure.Monitor.OpenTelemetry.Exporter;
using ChatBot.Application;
using ChatBot.Infrastructure.Persistence;
using ChatBot.Infrastructure.WhatsApp;
using ChatBot.Options;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OpenTelemetry;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

builder.Services.AddSingleton(sp =>
{
    var connectionString = sp.GetRequiredService<IConfiguration>()["AzureWebJobsStorage"]
        ?? throw new InvalidOperationException("Falta la configuración 'AzureWebJobsStorage'.");
    return new TableServiceClient(connectionString);
});

builder.Services.AddSingleton<IConversationRepository, TableStorageConversationRepository>();
builder.Services.AddSingleton<IDepartmentRepository, TableStorageDepartmentRepository>();
builder.Services.AddSingleton<IProcessedMessageRepository, TableStorageProcessedMessageRepository>();

builder.Services.Configure<WhatsAppOptions>(builder.Configuration.GetSection(WhatsAppOptions.SectionName));
builder.Services.AddSingleton<IWebhookSignatureValidator, WebhookSignatureValidator>();

builder.Services.AddHttpClient<IWhatsAppSender, WhatsAppCloudApiClient>((sp, http) =>
{
    var options = sp.GetRequiredService<IOptionsMonitor<WhatsAppOptions>>().CurrentValue;
    http.BaseAddress = new Uri($"https://graph.facebook.com/{options.ApiVersion}/");
    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.AccessToken);
});

builder.Services.AddSingleton<IMenuPresenter, MenuPresenter>();
builder.Services.AddSingleton<IRedirectionLinkBuilder, RedirectionLinkBuilder>();
builder.Services.AddSingleton<IConversationOrchestrator, ConversationOrchestrator>();

builder.Build().Run();
