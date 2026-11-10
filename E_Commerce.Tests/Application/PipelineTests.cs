using E_Commerce.Application;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Coupons.Commands.CreateCoupon;
using E_Commerce.Application.Features.Orders.Commands.CreateOrder;
using E_Commerce.Application.Features.Products.Queries.GetProducts;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace E_Commerce.Tests.Application;

/// <summary>Runs real handlers through the real mediator pipeline with in-memory fakes.</summary>
public class PipelineTests
{
    private static readonly ProductBrand Nike = new() { Id = 1, Name = "Nike" };
    private static readonly ProductType Shoes = new() { Id = 1, Name = "Shoes" };

    private static List<Product> Catalog()
    {
        var products = Enumerable.Range(1, 30).Select(i =>
        {
            var p = new Product
            {
                Id = i,
                Name = $"Product {i:00}",
                Description = i % 2 == 0 ? "even" : "odd",
                PictureUrl = $"Images/Products/{i}.jpg",
                Price = i * 10,
                BrandId = 1,
                ProductBrand = Nike,
                TypeId = 1,
                ProductType = Shoes,
                IsActive = i != 30, // product 30 is inactive
            };
            p.SetInitialStock(i % 5);
            return p;
        }).ToList();
        return products;
    }

    private static (ISender Sender, FakeReadRepository<Product> Products, ICacheService Cache) Build()
    {
        var products = new FakeReadRepository<Product>(Catalog());
        var cache = new FakeCacheService();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Media:BaseUrl"] = "https://api.test", ["Media:CdnBaseUrl"] = "https://cdn.test" })
            .Build());
        services.AddSingleton<ICacheService>(cache);
        services.AddSingleton<IReadRepository<Product>>(products);

        var sender = services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<ISender>();
        return (sender, products, cache);
    }

    [Fact]
    public async Task Products_are_paged_filtered_and_use_cdn_urls()
    {
        var (sender, _, _) = Build();

        var result = await sender.Send(new GetProductsQuery { PageIndex = 2, PageSize = 10, Sort = E_Commerce.Application.Features.Products.ProductSortOption.PriceAsc });

        Assert.True(result.IsSuccess);
        Assert.Equal(29, result.Value.TotalCount);            // inactive product excluded
        Assert.Equal(10, result.Value.Items.Count);
        Assert.Equal(110m, result.Value.Items[0].Price);     // page 2 starts at the 11th product
        Assert.StartsWith("https://cdn.test/Files/", result.Value.Items[0].PictureUrl);
    }

    [Fact]
    public async Task Second_identical_query_is_served_from_cache_until_invalidated()
    {
        var (sender, products, cache) = Build();
        var query = new GetProductsQuery { Search = "even" };

        var first = await sender.Send(query);
        var callsAfterFirst = products.Calls;
        var second = await sender.Send(query);

        Assert.Equal(first.Value.TotalCount, second.Value.TotalCount);
        Assert.Equal(callsAfterFirst, products.Calls); // no new repository call

        await cache.InvalidateTagAsync(CacheTags.Products);
        await sender.Send(query);
        Assert.True(products.Calls > callsAfterFirst);
    }

    [Fact]
    public async Task Invalid_command_is_rejected_before_the_handler_runs()
    {
        var (sender, _, _) = Build();

        // CreateCouponCommandHandler needs IUnitOfWork, which is NOT registered:
        // if validation didn't short-circuit, resolving the handler would throw.
        var result = await sender.Send(new CreateCouponCommand { Code = "x", Value = 150 });

        Assert.True(result.IsFailure);
        Assert.All(result.Errors, e => Assert.Equal(ErrorType.Validation, e.ErrorType));
        Assert.Contains(result.Errors, e => e.Code == "Code");
        Assert.Contains(result.Errors, e => e.Code == "Value"); // custom IValidator rule (> 100 %)
    }

    [Fact]
    public async Task Nested_objects_are_validated_too()
    {
        var (sender, _, _) = Build();

        var result = await sender.Send(new CreateOrderCommand
        {
            BasketId = "b1",
            DeliveryMethodId = 1,
            ShipToAddress = new() { FirstName = "", LastName = "Y", Street = "S", City = "C", Country = "EG" },
        });

        Assert.True(result.IsFailure);
        Assert.Contains(result.Errors, e => e.Code == "ShipToAddress.FirstName");
    }
}
