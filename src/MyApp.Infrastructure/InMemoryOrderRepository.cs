using System.Collections.Concurrent;
using MyApp.Application;
using MyApp.Domain;

namespace MyApp.Infrastructure;

/// <summary>
/// IOrderRepository の具体実装（アダプタ）。
/// Infrastructure は Application のインターフェースに依存して実装するが、
/// Application や Domain は Infrastructure を一切参照しない（依存方向は内向き）。
/// 実運用では EF Core などに置き換わる箇所。
/// </summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<Guid, Order> _store = new();

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        _store[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _store.TryGetValue(id, out var order);
        return Task.FromResult(order);
    }
}
