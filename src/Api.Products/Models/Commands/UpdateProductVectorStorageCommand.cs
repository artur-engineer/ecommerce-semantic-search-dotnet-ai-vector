using StrapiHeadless.Client.Models;

namespace Api.Products.Models.Commands;

public class UpdateProductVectorStorageCommand
{
    public ProductEntity Product { get; set; }
    public string Event { get; set; }
}