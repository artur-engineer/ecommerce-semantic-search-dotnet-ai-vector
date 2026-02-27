using Api.Products.Models.Commands;
using Api.Products.VectorStorage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using StrapiHeadless.Client;

namespace Api.Products.Handlers;

public class UpdateProductVectorStorageCommandHandler : ICommandHandler<UpdateProductVectorStorageCommand>
{
    private readonly VectorStoreCollection<int, ProductVector> _store;
    private readonly IEmbeddingGenerator<string, Embedding<float>> _generator;
    private readonly IStrapiClient _strapi;

    public UpdateProductVectorStorageCommandHandler(VectorStoreCollection<int, ProductVector> store,
        IEmbeddingGenerator<string, Embedding<float>> generator, IStrapiClient strapi)
    {
        _store = store;
        _generator = generator;
        _strapi = strapi;
    }
    
    public async Task Handle(UpdateProductVectorStorageCommand command, CancellationToken cancellationToken)
    {
        if (command.Event == StrapiEventTypes.Delete)
        {
            await _store.DeleteAsync(command.Product.Id, cancellationToken);
            return;
        }

        var product = new ProductVector()
        {
            Id = command.Product.Id,
            Brand = command.Product.Brand,
            Category = command.Product.Category.Name,
            Description = command.Product.Description,
            Price = command.Product.Price,
            Title = command.Product.Title
        };
        
        var embeddingText = $"""
                             Title: {product.Title}
                             Category: {product.Category}
                             Brand: {product.Brand}
                             Description: {product.Description}
                             """;

        product.Vector = await _generator.GenerateVectorAsync(embeddingText,null, cancellationToken);
        await _store.UpsertAsync(product, cancellationToken);
    }
}