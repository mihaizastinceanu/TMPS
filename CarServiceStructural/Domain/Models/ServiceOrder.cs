namespace CarServiceStructural.Domain.Models;

/// <summary>
/// A work order for one vehicle. Created only through ServiceOrderBuilder.
/// The order works only with IWorkItem, so it does not care whether an item is
/// a plain service, a package or something wrapped with extras.
/// </summary>
public class ServiceOrder
{
    public const decimal UrgentFeePercent = 20m;

    public int Number { get; }
    public Vehicle Vehicle { get; }
    public IReadOnlyList<IWorkItem> Items { get; }
    public string? Mechanic { get; }
    public string? Notes { get; }
    public bool IsUrgent { get; }

    internal ServiceOrder(int number, Vehicle vehicle, List<IWorkItem> items,
        string? mechanic, string? notes, bool isUrgent)
    {
        Number = number;
        Vehicle = vehicle;
        Items = items;
        Mechanic = mechanic;
        Notes = notes;
        IsUrgent = isUrgent;
    }

    public decimal TotalCost
    {
        get
        {
            var total = Items.Sum(item => item.Price);
            return IsUrgent ? total * (1 + UrgentFeePercent / 100m) : total;
        }
    }
}
