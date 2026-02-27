using Api.Products.VectorStorage;

namespace Api.Products.Models.Queries;

public class GetProductsQuery
{
    public string Query { get; set; }

    public class Result
    {
        public IEnumerable<ProductSearchItem> Products { get; set; }
        
        public record ProductSearchItem(string Title, string Description, double? Score);
    }
}