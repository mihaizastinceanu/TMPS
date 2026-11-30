using CarServiceStructural.Domain.Adapter;
using CarServiceStructural.Domain.Billing;
using CarServiceStructural.Domain.Builder;
using CarServiceStructural.Domain.Models;
using CarServiceStructural.Domain.Models.Parts;
using CarServiceStructural.Domain.Models.Services;
using CarServiceStructural.Domain.Pool;

namespace CarServiceStructural.Domain.Facade;

/// <summary>
/// Facade: hides the workshop's subsystems behind IServiceDesk. It contains no business rules of
/// its own: it only calls the subsystems in the right order and passes data between them.
/// </summary>
public class ServiceDeskFacade : IServiceDesk
{
    private readonly IReadOnlyList<IPartsSupplier> _suppliers;
    private readonly RepairBayPool _bays;
    private readonly InvoicePrinter _printer;
    private readonly Dictionary<ServiceOrder, RepairBay> _occupiedBays = new();

    public ServiceDeskFacade(IEnumerable<IPartsSupplier> suppliers, RepairBayPool bays, InvoicePrinter printer)
    {
        _suppliers = suppliers.ToList();
        _bays = bays;
        _printer = printer;
    }

    public SupplierPart FindBestOffer(string partCode)
    {
        return _suppliers
                   .Select(supplier => supplier.FindPart(partCode))
                   .Where(part => part is { InStock: true })
                   .MinBy(part => part!.Price)
               ?? throw new InvalidOperationException($"No supplier has part {partCode} in stock.");
    }

    public ServiceOrder OpenOrder(OrderRequest request)
    {
        // 1. buy the parts first: if one is missing, no order is created
        var parts = request.PartCodes.Select(FindBestOffer).ToList();

        // 2. build the order (Builder from Lab 1, which also registers it in the Singleton registry)
        var builder = new ServiceOrderBuilder().ForVehicle(request.Vehicle);
        foreach (var item in request.Items)
            builder.AddItem(item);
        foreach (var part in parts)
            builder.AddService(new PartInstallation(part));
        if (request.Mechanic is not null)
            builder.AssignMechanic(request.Mechanic);
        if (request.IsUrgent)
            builder.MarkUrgent();

        return builder.Build();
    }

    public RepairBay StartWork(ServiceOrder order)
    {
        var bay = _bays.Acquire(order);
        _occupiedBays[order] = bay;
        return bay;
    }

    public string FinishWork(ServiceOrder order)
    {
        if (!_occupiedBays.Remove(order, out var bay))
            throw new InvalidOperationException($"Work on order #{order.Number} was not started.");

        _bays.Release(bay);
        return _printer.Print(order);
    }
}
