using CarServiceStructural.Domain.Models;

namespace CarServiceStructural.Domain.Decorator;

/// <summary>
/// Decorator: base class for the extras a customer can add to a service or a package.
/// It has the same interface as the item it wraps and by default only forwards the calls,
/// so extras can be stacked on top of each other in any combination at runtime.
/// </summary>
public abstract class WorkItemDecorator : IWorkItem
{
    protected WorkItemDecorator(IWorkItem inner)
    {
        Inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    protected IWorkItem Inner { get; }

    public virtual string Description => Inner.Description;
    public virtual decimal Price => Inner.Price;
}
