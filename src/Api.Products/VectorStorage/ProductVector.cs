using Microsoft.Extensions.VectorData;

namespace Api.Products.VectorStorage;

public class ProductVector
{
    [VectorStoreKey] public int Id { get; set; }
    
    [VectorStoreData] public string Category { get; set; }

    [VectorStoreData] public string Brand { get; set; }

    [VectorStoreData] public decimal Price { get; set; }

    [VectorStoreData] public string Title { get; set; }

    [VectorStoreData] public string Description { get; set; }

    [VectorStoreVector(
        Dimensions: 384,
        DistanceFunction = DistanceFunction.CosineSimilarity)]
    public ReadOnlyMemory<float> Vector { get; set; }
}