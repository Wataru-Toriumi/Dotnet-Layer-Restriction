using MyApp.Domain;

namespace MyApp.Application;

/// <summary>注文登録ユースケースの入力。</summary>
public sealed record PlaceOrderCommand(string CustomerName, decimal TotalAmount);

/// <summary>
/// 注文を登録するユースケース。
/// Domain（エンティティ）と Application（ポート）にのみ依存し、具体的な永続化手段は知らない。
/// </summary>
public sealed class PlaceOrderUseCase
{
    private readonly IOrderRepository _repository;

    public PlaceOrderUseCase(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<Guid> ExecuteAsync(PlaceOrderCommand command, CancellationToken cancellationToken = default)
    {
        var order = new Order(Guid.NewGuid(), command.CustomerName, command.TotalAmount);
        order.Confirm();

        await _repository.AddAsync(order, cancellationToken);
        return order.Id;
    }
}
