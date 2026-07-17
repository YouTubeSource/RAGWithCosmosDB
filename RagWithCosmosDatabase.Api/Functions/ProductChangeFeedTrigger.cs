using System.Security.Cryptography;
using System.Text;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using OpenAI.Embeddings;
using RagWithCosmosDatabase.Api.Models;

namespace RagWithCosmosDatabase.Api.Functions;

public class ProductChangeFeedTrigger(
    CosmosClient cosmosClient,
    EmbeddingClient embeddingClient,
    ILogger<ProductChangeFeedTrigger> logger)
{
    private readonly Container _productsContainer = cosmosClient.GetContainer("catalog", "products");

    [Function("ProductChangeFeedTrigger")]
    public async Task Run(
        [CosmosDBTrigger(
            databaseName: "catalog",
            containerName: "products",
            Connection = "CosmosConnection",
            LeaseContainerName = "products-leases",
            CreateLeaseContainerIfNotExists = false)]
        IReadOnlyList<Product> changedProducts)
    {
        foreach (var product in changedProducts)
        {
            var embeddingInput = $"{product.Title} — {product.Description}";
            var currentHash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(embeddingInput)));

            // Nothing meaning-bearing changed (e.g. only price was updated,
            // or this event IS the re-embed write from last time) — skip.
            if (currentHash == product.ContentHash)
            {
                logger.LogInformation("{Id} content unchanged, skipping re-embed", product.Id);
                continue;
            }

            OpenAIEmbedding embedding = await embeddingClient.GenerateEmbeddingAsync(embeddingInput);

            var refreshed = product with
            {
                Embedding = embedding.ToFloats().ToArray(),
                ContentHash = currentHash
            };

            // Cosmos needs the serialized field name to match the partition key path (/category).
            var document = new
            {
                id = refreshed.Id,
                category = refreshed.Category,
                title = refreshed.Title,
                description = refreshed.Description,
                price = refreshed.Price,
                embedding = refreshed.Embedding,
                contentHash = refreshed.ContentHash
            };

            await _productsContainer.UpsertItemAsync(document, new PartitionKey(refreshed.Category));
            logger.LogInformation("Re-embedded {Id} after content change", product.Id);
        }
    }
}
