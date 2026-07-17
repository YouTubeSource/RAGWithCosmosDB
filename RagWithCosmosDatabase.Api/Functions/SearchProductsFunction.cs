using System.Net;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using OpenAI.Embeddings;

namespace RagWithCosmosDatabase.Api.Functions;

public class SearchProductsFunction(
    CosmosClient cosmosClient,
    EmbeddingClient embeddingClient,
    ILogger<SearchProductsFunction> logger)
{
    private readonly Container _container =
        cosmosClient.GetContainer("catalog", "products");

    [Function("SearchProducts")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "products/search")]
        HttpRequestData req)
    {
        var query = System.Web.HttpUtility
            .ParseQueryString(req.Url.Query)["q"];

        if (string.IsNullOrWhiteSpace(query))
        {
            var bad = req.CreateResponse(HttpStatusCode.BadRequest);
            await bad.WriteAsJsonAsync(new { error = "Query parameter 'q' is required." });
            return bad;
        }

        // 1. Embed the search query with the same model used at seed time
        OpenAIEmbedding queryEmbedding = await embeddingClient.GenerateEmbeddingAsync(query);
        float[] vector = queryEmbedding.ToFloats().ToArray();

        // 2. Rank the catalog by cosine distance to the query vector
        const string sql = """
            SELECT TOP 1
                c.id, c.title, c.description, c.price,
                VectorDistance(c.embedding, @queryVector) AS score
            FROM c
            ORDER BY VectorDistance(c.embedding, @queryVector)
            """;

        var queryDef = new QueryDefinition(sql)
            .WithParameter("@queryVector", vector);

        var iterator = _container.GetItemQueryIterator<ProductResult>(queryDef);
        var results = new List<ProductResult>();

        while (iterator.HasMoreResults)
        {
            var page = await iterator.ReadNextAsync();
            results.AddRange(page);
        }

        logger.LogInformation("Query {Query} returned {Count} results", query, results.Count);

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(results);
        return response;
    }
}

public record ProductResult(string Id, string Title, string Description, decimal Price, double Score);