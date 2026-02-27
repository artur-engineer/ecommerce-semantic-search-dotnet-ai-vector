using System.ClientModel;
using System.Text.Json;
using Api.Products.Handlers;
using Api.Products.HostedServices;
using Api.Products.Models.Commands;
using Api.Products.Models.Queries;
using Api.Products.VectorStorage;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using Microsoft.SemanticKernel.Connectors.InMemory;
using Newtonsoft.Json;
using OpenAI;
using RestEase;
using StrapiHeadless.Client;
using StrapiHeadless.Client.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<InMemoryVectorStore>();
builder.Services.AddSingleton<VectorStoreCollection<int, ProductVector>>(sp =>
{
    var store = sp.GetRequiredService<InMemoryVectorStore>();
    var collection = store.GetCollection<int, ProductVector>("products");
    collection.EnsureCollectionExistsAsync().GetAwaiter().GetResult();
    return collection;
});
builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var key = config["OpenAIKey"];
    var model = config["ModelName"];

    return new OpenAIClient(new ApiKeyCredential(key))
        .GetEmbeddingClient(model)
        .AsIEmbeddingGenerator();
});
builder.Services.AddScoped<SeedStrapiProductsCommandHandler>();
builder.Services.AddScoped<SyncProductVectorStorageCommandHandler>();
builder.Services.AddScoped<UpdateProductVectorStorageCommandHandler>();
builder.Services.AddScoped<GetProductsQueryHandler>();

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddHostedService<StartupInitializerHostedService>();
builder.Services.AddSingleton<StrapiConfiguration>(sp =>
{
    var conf = new StrapiConfiguration();
    builder.Configuration.GetSection("StrapiConfiguration").Bind(conf);
    return conf;
});

builder.Services.AddScoped<IStrapiClient>(sp =>
{
    var conf = sp.GetRequiredService<StrapiConfiguration>();
    var client = RestClient.For<IStrapiClient>(conf.Url);
    client.Authorization =
        $"Bearer {conf.AuthToken}";
    return client;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/ping", async () => { return await Task.FromResult("pong"); });

app.MapGet("/search",
    async (GetProductsQueryHandler handler, [AsParameters] GetProductsQuery query,
        CancellationToken cancellationToken) => Results.Ok((object?)await handler.Handle(query, cancellationToken)));

app.MapPost("/update-product",
    async (HttpContext context, StrapiWebhook webhook, UpdateProductVectorStorageCommandHandler handler, StrapiConfiguration config, CancellationToken token) =>
    {
        if (!context.Request.Headers.TryGetValue("x-strapi-key", out var providedKey))
        {
            return Results.Unauthorized();
        }
        
        if (!string.Equals(providedKey, config.WebhookKey, StringComparison.Ordinal))
        {
            return Results.Unauthorized();
        }


        
        if (webhook.Model != StrapiContentTypes.Product)
        {
            return Results.NoContent();
        }

        var product = JsonConvert.DeserializeObject<ProductEntity>(webhook.Entry.ToString());

        if (product == null)
        {
            return Results.BadRequest("Invalid product payload.");
        }

        await handler.Handle(new UpdateProductVectorStorageCommand
        {
            Product = product,
            Event = webhook.Event,
        }, token);
        return Results.Ok();
    });

app.UseHttpsRedirection();


app.Run();