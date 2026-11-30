namespace CarServiceStructural.Domain.Models;

/// <summary>
/// Anything that can be put on an order and paid for: a single service, a package,
/// or one of them wrapped with extras. Decorator: this is the Component interface.
/// </summary>
public interface IWorkItem
{
    string Description { get; }
    decimal Price { get; }
}
