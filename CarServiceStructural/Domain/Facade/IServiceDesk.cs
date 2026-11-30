using CarServiceStructural.Domain.Models;
using CarServiceStructural.Domain.Models.Parts;

namespace CarServiceStructural.Domain.Facade;

/// <summary>
/// Facade: the one simple entry point of the workshop for the client.
/// Behind it are the parts suppliers, the order builder, the order registry,
/// the repair bay pool and the invoice printer.
/// </summary>
public interface IServiceDesk
{
    /// <summary>Asks all suppliers and returns the cheapest offer that is in stock.</summary>
    SupplierPart FindBestOffer(string partCode);

    /// <summary>Buys the needed parts and creates the order.</summary>
    ServiceOrder OpenOrder(OrderRequest request);

    /// <summary>Puts the car of the order into a free repair bay.</summary>
    RepairBay StartWork(ServiceOrder order);

    /// <summary>Frees the repair bay and returns the invoice text.</summary>
    string FinishWork(ServiceOrder order);
}

/// <summary>
/// What the customer asks for at the desk.
/// </summary>
public class OrderRequest
{
    public OrderRequest(Vehicle vehicle)
    {
        Vehicle = vehicle;
    }

    public Vehicle Vehicle { get; }
    public List<IWorkItem> Items { get; } = new();
    public List<string> PartCodes { get; } = new();
    public string? Mechanic { get; init; }
    public bool IsUrgent { get; init; }
}
