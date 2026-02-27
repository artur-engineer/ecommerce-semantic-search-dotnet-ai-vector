using Api.Products.Models.Queries;
using Api.Products.VectorStorage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace Api.Products.Handlers;

public class GetProductsQueryHandler : IQueryHandler<GetProductsQuery, GetProductsQuery.Result>
{
    private readonly VectorStoreCollection<int, ProductVector> _store;
    private readonly IEmbeddingGenerator<string, Embedding<float>> _generator;

    public GetProductsQueryHandler(VectorStoreCollection<int, ProductVector> store,
        IEmbeddingGenerator<string, Embedding<float>> generator)
    {
        _store = store;
        _generator = generator;
    }

    public async Task<GetProductsQuery.Result> Handle(GetProductsQuery query, CancellationToken cancellationToken)
    {
        ReadOnlyMemory<float> queryEmbedding = await _generator.GenerateVectorAsync(query.Query);

        var results = await
            _store.SearchAsync(queryEmbedding, top: 5, cancellationToken: cancellationToken)
                .ToListAsync(cancellationToken);

        return new GetProductsQuery.Result
        {
            Products = results.Select(s => new GetProductsQuery.Result.ProductSearchItem(s.Record.Title,  s.Record.Description, s.Score))
        };
    }
}