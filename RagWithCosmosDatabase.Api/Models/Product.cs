using System.Text.Json.Serialization;

namespace RagWithCosmosDatabase.Api.Models;

public record Product
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("category")]
    // partition key
    public required string Category { get; init; }

    [JsonPropertyName("title")]
    public required string Title { get; init; }

    [JsonPropertyName("description")]
    public required string Description { get; init; }

    [JsonPropertyName("price")]
    public decimal Price { get; init; }

    [JsonPropertyName("embedding")]
    public float[]? Embedding { get; set; }

    [JsonPropertyName("contentHash")]
    // SHA-256 of "title — description" at the time embedding was last generated
    public string? ContentHash { get; set; }
}