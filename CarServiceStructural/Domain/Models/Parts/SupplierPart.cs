namespace CarServiceStructural.Domain.Models.Parts;

/// <summary>
/// A part offered by an external supplier, already translated to the workshop's terms:
/// our part code, a price in MDL and whether the supplier has it in stock.
/// </summary>
public sealed record SupplierPart(string Code, string Name, string Supplier, decimal Price, bool InStock) : IPart;
