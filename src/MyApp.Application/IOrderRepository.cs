using MyApp.Domain;

namespace MyApp.Application;

/// <summary>
/// 永続化のためのポート（出力ポート）。
/// インターフェースを Application 側に置くことで、依存の向きを Infrastructure → Application に反転させる（依存性逆転）。
/// </summary>
public interface IOrderRepository
{
    Task AddAsync(Order order, CancellationToken cancellationToken = default);

    Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken = default);
}
