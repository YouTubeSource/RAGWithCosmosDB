using System.Net;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using RagWithCosmosDatabase.Api.Models;

namespace RagWithCosmosDatabase.Api.Functions;

public class UpdateProductFunction(CosmosClient cosmosClient, ILogger<UpdateProductFunction> logger)
{
    private readonly Container _container = cosmosClient.GetContainer("catalog", "products");

    [Function("UpdateProduct")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "put", Route = "products/{category}/{id}")]
        HttpRequestData req,
        string category,
        string id)
    {
        var body = await req.ReadFromJsonAsync<UpdateProductRequest>();

        if (body is null)
        {
            var bad = req.CreateResponse(HttpStatusCode.BadRequest);
            await bad.WriteAsJsonAsync(new { error = "Request body is required." });
            return bad;
        }

        // Build a patch of only the fields the caller actually sent.
        // Embedding and contentHash are intentionally never touched here —
        // that's the change feed trigger's job.
        var patchOps = new List<PatchOperation>();
        if (body.Title is not null)
            patchOps.Add(PatchOperation.Replace("/title", body.Title));
        if (body.Description is not null)
            patchOps.Add(PatchOperation.Replace("/description", body.Description));
        if (body.Price is not null)
            patchOps.Add(PatchOperation.Replace("/price", body.Price));

        if (patchOps.Count == 0)
        {
            var noop = req.CreateResponse(HttpStatusCode.BadRequest);
            await noop.WriteAsJsonAsync(new { error = "Nothing to update." });
            return noop;
        }

        var updated = await _container.PatchItemAsync<Product>(
            id, new PartitionKey(category), patchOps);

        logger.LogInformation("Updated product {Id}; change feed will re-embed if needed", id);

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(updated.Resource);
        return response;
    }
}

public record UpdateProductRequest(string? Title, string? Description, decimal? Price);