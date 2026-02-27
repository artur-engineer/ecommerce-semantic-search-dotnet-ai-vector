using Api.Products.Models.Commands;
using Newtonsoft.Json;
using StrapiHeadless.Client;
using StrapiHeadless.Client.Commands;
using StrapiHeadless.Client.Models;

namespace Api.Products.Handlers;

public class SeedStrapiProductsCommandHandler : ICommandHandler<SeedStrapiProductsCommand>
{
    private readonly IStrapiClient _strapi;

    public SeedStrapiProductsCommandHandler(IStrapiClient strapi)
    {
        _strapi = strapi;
    }
    
    public async Task Handle(SeedStrapiProductsCommand command, CancellationToken cancellationToken)
    {

        var categoriesResponse = await _strapi.GetCategories();
        var categories = categoriesResponse.Data;

        if (!categories.Any())
        {
            var categoriesSeed = await File.ReadAllTextAsync("categories-seed.json");
            categories = JsonConvert.DeserializeObject<List<CategoryEntity>>(categoriesSeed);

            foreach (var category in categories)
            {
                var res = await _strapi.CreateCategory(new CreateCategoryCommand
                {
                    Data = new CreateCategoryCommand.CategoryData()
                    {
                        Name = category.Name
                    }
                });

                category.Id = res.Data.Id;
                category.DocumentId = res.Data.DocumentId;
            }
        }

        var productsResponse = await _strapi.GetProducts();
        var products = productsResponse.Data;

        if (products.Any())
        {
            return;
        }

        var productSeed = await File.ReadAllTextAsync("products-seed.json");
        products = JsonConvert.DeserializeObject<List<ProductEntity>>(productSeed) ??
                   throw new InvalidOperationException("Cannot  read products seed.");

        var categoryDictionary = categories.ToDictionary(c => c.Name, c => c.DocumentId);

        await Parallel.ForEachAsync(products, new ParallelOptions
        {
            MaxDegreeOfParallelism = 5
        }, async (product,token) =>
        {
            await _strapi.CreateProduct(new CreateProductCommand
            {
                Data = new CreateProductCommand.ProductData
                {
                    Description = product.Description,
                    Title = product.Title,
                    Price = product.Price,
                    Brand = product.Brand,
                    Category = categoryDictionary[product.Category.Name]
                }
            });
        });
    }
}