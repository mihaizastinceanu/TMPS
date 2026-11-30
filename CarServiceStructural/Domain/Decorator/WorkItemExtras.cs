using CarServiceStructural.Domain.Models;

namespace CarServiceStructural.Domain.Decorator;

/// <summary>
/// The car is washed before it is returned. Flat fee.
/// </summary>
public class CarWashDecorator : WorkItemDecorator
{
    public const decimal Fee = 150.00m;

    public CarWashDecorator(IWorkItem inner) : base(inner) { }

    public override string Description => $"{Inner.Description} + car wash";
    public override decimal Price => Inner.Price + Fee;
}

/// <summary>
/// A driver picks the car up from the customer's home and brings it back. Flat fee.
/// </summary>
public class PickupDeliveryDecorator : WorkItemDecorator
{
    public const decimal Fee = 250.00m;

    public PickupDeliveryDecorator(IWorkItem inner) : base(inner) { }

    public override string Description => $"{Inner.Description} + pick-up and delivery";
    public override decimal Price => Inner.Price + Fee;
}

/// <summary>
/// 24-month warranty on the wrapped work instead of the usual 6 months.
/// Costs a percentage of everything it wraps.
/// </summary>
public class ExtendedWarrantyDecorator : WorkItemDecorator
{
    public const decimal Percent = 10m;

    public ExtendedWarrantyDecorator(IWorkItem inner) : base(inner) { }

    public override string Description => $"{Inner.Description} + 24-month warranty";
    public override decimal Price => Inner.Price * (1 + Percent / 100m);
}
