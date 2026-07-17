using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using OpenAI.Embeddings;
using RagWithCosmosDatabase.Api.Models;

namespace RagWithCosmosDatabase.Api.Functions;

public class SeedProductsFunction(
    CosmosClient cosmosClient,
    EmbeddingClient embeddingClient,
    ILogger<SeedProductsFunction> logger)
{
    private readonly Container _container =
        cosmosClient.GetContainer("catalog", "products");

    [Function("SeedProducts")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "products/seed")]
        HttpRequestData req)
    {
        var count = 0;

        foreach (var item in ProductCatalog.Items)
        {
            var embeddingInput = $"{item.Title} — {item.Description}";

            OpenAIEmbedding embedding = await embeddingClient
                .GenerateEmbeddingAsync(embeddingInput);

            var product = item with
            {
                Embedding = embedding.ToFloats().ToArray(),
                ContentHash = Convert.ToHexString(
                    SHA256.HashData(Encoding.UTF8.GetBytes(embeddingInput)))
            };

            // Cosmos partition key paths are matched against the serialized JSON document.
            // Send an explicit document shape so the stored field names stay aligned with /category.
            var document = new
            {
                id = product.Id,
                category = product.Category,
                title = product.Title,
                description = product.Description,
                price = product.Price,
                embedding = product.Embedding,
                contentHash = product.ContentHash
            };

            await _container.UpsertItemAsync(document, new PartitionKey(product.Category));
            count++;
        }

        logger.LogInformation("Seeded {Count} products", count);

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new { seeded = count });
        return response;
    }
}
