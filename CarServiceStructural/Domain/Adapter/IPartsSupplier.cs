using CarServiceStructural.Domain.Models.Parts;

namespace CarServiceStructural.Domain.Adapter;

/// <summary>
/// Adapter: the Target interface. This is how the workshop wants to talk to every parts supplier,
/// no matter in which format the supplier publishes its price list.
/// </summary>
public interface IPartsSupplier
{
    string Name { get; }

    /// <summary>
    /// Returns the supplier's offer for the part code, or null if the supplier does not sell it.
    /// </summary>
    SupplierPart? FindPart(string partCode);
}
