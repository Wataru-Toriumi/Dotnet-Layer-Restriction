namespace MyApp.Domain;

/// <summary>
/// 注文を表すドメインエンティティ。
/// このレイヤーは他のどのレイヤー・外部ライブラリにも依存しない（純粋な業務ルールのみ）。
/// </summary>
public sealed class Order
{
    public Guid Id { get; }
    public string CustomerName { get; }
    public decimal TotalAmount { get; private set; }
    public bool IsConfirmed { get; private set; }

    public Order(Guid id, string customerName, decimal totalAmount)
    {
        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new ArgumentException("顧客名は必須です。", nameof(customerName));
        }

        if (totalAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAmount), "金額は0以上である必要があります。");
        }

        Id = id;
        CustomerName = customerName;
        TotalAmount = totalAmount;
        IsConfirmed = false;
    }

    /// <summary>注文を確定する（業務ルール）。</summary>
    public void Confirm()
    {
        if (TotalAmount <= 0)
        {
            throw new InvalidOperationException("金額が0の注文は確定できません。");
        }

        IsConfirmed = true;
    }
}
