using Azure.AI.OpenAI;
using Azure.Identity;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

var credential = new DefaultAzureCredential();

builder.Services.AddSingleton(new CosmosClient(
    accountEndpoint: builder.Configuration["CosmosEndpoint"],
    tokenCredential: credential));

builder.Services.AddSingleton(_ =>
{
    var foundryEndpoint = new Uri(builder.Configuration["FoundryEndpoint"]!);
    var azureClient = new AzureOpenAIClient(foundryEndpoint, credential);
    return azureClient.GetEmbeddingClient("text-embedding-3-small");
});

// builder.Services.AddOpenTelemetry()
//     .UseFunctionsWorkerDefaults()
//     .UseAzureMonitorExporter();

builder.Build().Run();