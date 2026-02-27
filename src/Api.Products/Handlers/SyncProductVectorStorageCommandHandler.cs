using Api.Products.Models.Commands;
using Api.Products.VectorStorage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using StrapiHeadless.Client;

namespace Api.Products.Handlers;

public class SyncProductVectorStorageCommandHandler : ICommandHandler<SyncProductVectorStorageCommand>
{
    private readonly VectorStoreCollection<int, ProductVector> _store;
    private readonly IEmbeddingGenerator<string, Embedding<float>> _generator;
    private readonly IStrapiClient _strapi;

    public SyncProductVectorStorageCommandHandler(VectorStoreCollection<int, ProductVector> store,
        IEmbeddingGenerator<string, Embedding<float>> generator, IStrapiClient strapi)
    {
        _store = store;
        _generator = generator;
        _strapi = strapi;
    }

    public async Task Handle(SyncProductVectorStorageCommand command, CancellationToken cancellationToken)
    {
        await _store.EnsureCollectionExistsAsync(cancellationToken);

        var productsResponse = await _strapi.GetProducts();
        var products = productsResponse.Data;

        var productVectorCollection = products.Select(s => new ProductVector
        {
            Brand = s.Brand,
            Category = s.Category.Name,
            Description = s.Description,
            Id = s.Id,
            Price = s.Price,
            Title = s.Title,
        }).ToList();

        await Parallel.ForEachAsync(productVectorCollection, new ParallelOptions
        {
            MaxDegreeOfParallelism = 5,
            CancellationToken = cancellationToken
        }, async (product, token) =>
        {
            var embeddingText = $"""
                                 Title: {product.Title}
                                 Category: {product.Category}
                                 Brand: {product.Brand}
                                 Description: {product.Description}
                                 """;

            product.Vector = await _generator.GenerateVectorAsync(embeddingText,null, token);
            await _store.UpsertAsync(product, token);
        });
    }
}