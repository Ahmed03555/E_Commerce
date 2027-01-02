using System.Linq.Expressions;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Auth.Commands.ForgotPassword;
using E_Commerce.Application.Features.Basket.Commands.AddBasketItem;
using E_Commerce.Application.Features.Basket.Commands.RemoveBasketItem;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Baskets;
using E_Commerce.Domain.Entities.Products;
using Microsoft.Extensions.Options;

namespace E_Commerce.Tests.Application;

public class NewEndpointTests
{
    private sealed class Baskets(bool locked = false) : IBasketRepository
    {
        private sealed class Release : IAsyncDisposable
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }

        public CustomerBasket? Stored;

        public Task<CustomerBasket?> GetAsync(string id, CancellationToken ct = default) => Task.FromResult(Stored);

        public Task<CustomerBasket?> UpsertAsync(CustomerBasket basket, TimeSpan? timeToLive = null, CancellationToken ct = default)
        {
            Stored = basket;
            return Task.FromResult<CustomerBasket?>(basket);
        }

        public Task<bool> DeleteAsync(string id, CancellationToken ct = default) => Task.FromResult(true);

        public Task<IAsyncDisposable?> TryLockCheckoutAsync(string basketId, CancellationToken ct = default) =>
            Task.FromResult<IAsyncDisposable?>(locked ? null : new Release());
    }

    private sealed class Jobs : IBackgroundJobService
    {
        public int Enqueued;
        public string Enqueue<TJob>(Expression<Func<TJob, Task>> job) => (++Enqueued).ToString();
        public string Schedule<TJob>(Expression<Func<TJob, Task>> job, TimeSpan delay) => "1";
    }

    private static AddBasketItemCommandHandler AddHandler(Baskets baskets, int stock)
    {
        var product = new Product { Id = 1, Name = "Tea", Price = 20, PictureUrl = "t.png" };
        product.SetInitialStock(stock);
        return new AddBasketItemCommandHandler(
            baskets, new FakeReadRepository<Product>([product]), new ImageUrlBuilder(Options.Create(new MediaSettings())));
    }

    [Fact]
    public async Task Adding_an_item_uses_the_server_price_and_merges_lines()
    {
        var baskets = new Baskets();
        var handler = AddHandler(baskets, stock: 10);

        await handler.Handle(new AddBasketItemCommand { BasketId = "b", ProductId = 1, Quantity = 2 }, default);
        var result = await handler.Handle(new AddBasketItemCommand { BasketId = "b", ProductId = 1, Quantity = 3 }, default);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, baskets.Stored!.Items.Single().Quantity);
        Assert.Equal(20m, baskets.Stored.Items.Single().Price);
    }

    [Fact]
    public async Task Cannot_add_more_than_the_stock()
    {
        var baskets = new Baskets();
        var result = await AddHandler(baskets, stock: 1)
            .Handle(new AddBasketItemCommand { BasketId = "b", ProductId = 1, Quantity = 2 }, default);

        Assert.True(result.IsFailure);
        Assert.True(baskets.Stored is null);
    }

    [Fact]
    public async Task Basket_is_not_changed_while_another_request_holds_it()
    {
        var baskets = new Baskets(locked: true);
        var result = await new RemoveBasketItemCommandHandler(baskets)
            .Handle(new RemoveBasketItemCommand("b", 1), default);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task Forgot_password_always_succeeds_and_only_queues_a_job()
    {
        var jobs = new Jobs();
        var result = await new ForgotPasswordCommandHandler(jobs)
            .Handle(new ForgotPasswordCommand { Email = "nobody@x.com" }, default);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, jobs.Enqueued);
    }

    [Fact]
    public void Rating_stays_correct_after_edit_and_delete()
    {
        var product = new Product();
        product.ApplyNewRating(5);
        product.ApplyNewRating(3);

        product.ChangeRating(3, 1);
        Assert.Equal(3d, product.AverageRating);

        product.RemoveRating(5);
        Assert.Equal(1d, product.AverageRating);

        product.RemoveRating(1);
        Assert.Equal(0, product.ReviewCount);
    }
}
