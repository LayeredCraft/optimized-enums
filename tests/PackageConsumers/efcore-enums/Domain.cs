using LayeredCraft.OptimizedEnums;
using LayeredCraft.OptimizedEnums.EFCore;

namespace Domain;

[OptimizedEnumEfCore(OptimizedEnumEfCoreStorage.ByValue)]
public sealed partial class OrderStatus : OptimizedEnum<OrderStatus, int>
{
    public static readonly OrderStatus Pending = new(1, nameof(Pending));
    public static readonly OrderStatus Paid = new(2, nameof(Paid));
    private OrderStatus(int value, string name) : base(value, name) { }
}

public sealed class Order
{
    public int Id { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
}
