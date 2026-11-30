using CarServiceStructural.Domain.Models;
using CarServiceStructural.Domain.Models.Parts;
using CarServiceStructural.Domain.Prototype;

namespace CarServiceStructural.Domain.Models.Services;

/// <summary>
/// Base class for every repair service: labor cost plus the parts it uses.
/// </summary>
public abstract class RepairService : IPrototype<RepairService>, IWorkItem
{
    private List<IPart> _parts;

    public abstract string Name { get; }
    public abstract decimal LaborCost { get; }

    protected RepairService(IEnumerable<IPart> parts)
    {
        _parts = parts.ToList();
    }

    public IReadOnlyList<IPart> Parts => _parts;

    public decimal TotalCost => LaborCost + _parts.Sum(p => p.Price);

    // Decorator: a single service is a ConcreteComponent.
    string IWorkItem.Description => Name;
    decimal IWorkItem.Price => TotalCost;

    /// <summary>
    /// Copies the service with its own parts list, so changing the copy does not change the original.
    /// </summary>
    public RepairService Clone()
    {
        var copy = (RepairService)MemberwiseClone();
        copy._parts = new List<IPart>(_parts);
        return copy;
    }
}
