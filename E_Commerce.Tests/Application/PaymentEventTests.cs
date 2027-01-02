using System.Linq.Expressions;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Orders.Services;
using E_Commerce.Application.Features.Payments.Commands.ProcessPaymentEvent;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Payments;
using E_Commerce.Domain.Specifications;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace E_Commerce.Tests.Application;

public class PaymentEventTests
{
    private sealed class MemoryRepository<TEntity, TKey> : IRepository<TEntity, TKey> where TEntity : BaseEntity<TKey>
    {
        public List<TEntity> Items { get; } = [];
        public void Add(TEntity entity) => Items.Add(entity);
        public void AddRange(IEnumerable<TEntity> entities) => Items.AddRange(entities);
        public void Update(TEntity entity) { }
        public void Remove(TEntity entity) => Items.Remove(entity);
        public Task<TEntity?> GetByIdAsync(TKey id, CancellationToken ct = default) =>
            Task.FromResult(Items.FirstOrDefault(e => Equals(e.Id, id)));
        public Task<TEntity?> FirstOrDefaultAsync(ISpecification<TEntity> spec, CancellationToken ct = default) =>
            Task.FromResult(Items.AsQueryable().FirstOrDefault(spec.Criteria!));
        public Task<IReadOnlyList<TEntity>> ListAsync(ISpecification<TEntity> spec, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TEntity>>(Items.AsQueryable().Where(spec.Criteria!).ToList());
        public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default) =>
            Task.FromResult(Items.AsQueryable().Any(predicate));
    }

    private sealed class MemoryUnitOfWork : IUnitOfWork
    {
        private readonly Dictionary<Type, object> _repositories = [];

        public IRepository<TEntity, TKey> Repository<TEntity, TKey>() where TEntity : BaseEntity<TKey>
        {
            if (!_repositories.TryGetValue(typeof(TEntity), out var repository))
                _repositories[typeof(TEntity)] = repository = new MemoryRepository<TEntity, TKey>();
            return (IRepository<TEntity, TKey>)repository;
        }

        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation, CancellationToken ct = default) where TResult : Result => operation(ct);
    }

    private sealed class NoJobs : IBackgroundJobService
    {
        public string Enqueue<TJob>(Expression<Func<TJob, Task>> job) => "1";
        public string Schedule<TJob>(Expression<Func<TJob, Task>> job, TimeSpan delay) => "1";
    }

    [Fact]
    public async Task Underpaid_order_is_never_marked_as_paid()
    {
        var uow = new MemoryUnitOfWork();
        var order = new Order("a@b.com", [], 1, 10, new OrderAddress(), 500, 0, null, PaymentMethod.Card, "pi_cheap");
        uow.Repository<Order, Guid>().Add(order);
        var recorder = new OrderPaymentRecorder(uow, Options.Create(new PaymentSettings()), TimeProvider.System);
        var handler = new ProcessPaymentEventCommandHandler(
            uow, recorder, new NoJobs(), NullLogger<ProcessPaymentEventCommandHandler>.Instance);

        // Paid 1.00 for a 510.00 order.
        var result = await handler.Handle(new ProcessPaymentEventCommand("pi_cheap", true, 100, null), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Pending, order.Status);
        var payments = (MemoryRepository<PaymentTransaction, long>)uow.Repository<PaymentTransaction, long>();
        Assert.Equal(PaymentStatus.Failed, payments.Items.Single().Status);
    }
}
