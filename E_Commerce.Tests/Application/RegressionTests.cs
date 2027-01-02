using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Behaviors;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Application.Features.Basket.Commands.UpsertBasket;
using E_Commerce.Application.Features.Products.Commands.UploadProductImage;
using E_Commerce.Application.Features.Products.Queries.GetProducts;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Baskets;
using E_Commerce.Domain.Entities.Products;
using Microsoft.Extensions.Options;

namespace E_Commerce.Tests.Application;

/// <summary>One test per bug / edge case found in the code review.</summary>
public class RegressionTests
{
    private sealed class MemoryBaskets : IBasketRepository
    {
        public CustomerBasket? Stored;

        public Task<CustomerBasket?> GetAsync(string id, CancellationToken ct = default) => Task.FromResult(Stored);

        public Task<CustomerBasket?> UpsertAsync(CustomerBasket basket, TimeSpan? timeToLive = null, CancellationToken ct = default)
        {
            Stored = basket;
            return Task.FromResult<CustomerBasket?>(basket);
        }

        public Task<bool> DeleteAsync(string id, CancellationToken ct = default) => Task.FromResult(true);

        public Task<IAsyncDisposable?> TryLockCheckoutAsync(string basketId, CancellationToken ct = default) =>
            Task.FromResult<IAsyncDisposable?>(null);
    }

    [Fact]
    public async Task Client_cannot_overwrite_server_owned_basket_fields()
    {
        var baskets = new MemoryBaskets
        {
            Stored = new CustomerBasket { Id = "b1", PaymentIntentId = "pi_mine", ClientSecret = "secret", ShippingPrice = 10 },
        };
        var handler = new UpsertBasketCommandHandler(
            baskets, new FakeReadRepository<Product>([]), new ImageUrlBuilder(Options.Create(new MediaSettings())));

        await handler.Handle(
            new UpsertBasketCommand(new BasketDto { Id = "b1", PaymentIntentId = "pi_stolen", ClientSecret = "x", ShippingPrice = 0 }),
            default);

        Assert.Equal("pi_mine", baskets.Stored!.PaymentIntentId);
        Assert.Equal("secret", baskets.Stored.ClientSecret);
        Assert.Equal(10m, baskets.Stored.ShippingPrice);
    }

    [Fact]
    public void Huge_page_index_cannot_overflow_skip()
    {
        var query = new GetProductsQuery { PageIndex = int.MaxValue, PageSize = 50 };
        Assert.True((long)(query.PageIndex - 1) * query.PageSize <= int.MaxValue);
    }

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 }, ".jpg", true)]
    [InlineData(new byte[] { 0x3C, 0x68, 0x74, 0x6D, 0x6C, 0x3E, 0, 0, 0, 0, 0, 0 }, ".jpg", false)]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF }, ".jpg", false)]
    public async Task Upload_is_checked_by_content(byte[] bytes, string extension, bool expected)
    {
        using var stream = new MemoryStream(bytes);
        Assert.Equal(expected, await ImageSignature.MatchesAsync(stream, extension, default));
        Assert.Equal(0L, stream.Position); // the file is still saved from the start
    }

    private sealed record SlowQuery : E_Commerce.Application.Abstractions.Messaging.IRequest<Result<int>>,
        E_Commerce.Application.Abstractions.Caching.ICacheableQuery
    {
        public string CacheKey => "hot";
        public string CacheTag => "stampede-test";
        public TimeSpan? CacheDuration => TimeSpan.FromMinutes(1);
    }

    [Fact]
    public async Task Concurrent_cache_misses_run_the_query_once()
    {
        var behavior = new QueryCachingBehavior<SlowQuery, Result<int>>(
            new FakeCacheService(), Options.Create(new PerformanceSettings()));
        var calls = 0;

        var results = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => Task.Run(() =>
            behavior.Handle(new SlowQuery(), async () =>
            {
                Interlocked.Increment(ref calls);
                await Task.Delay(50);
                return Result<int>.Ok(42);
            }, default))));

        Assert.Equal(1, calls);
        Assert.True(results.All(r => r.Value == 42));
    }
}
