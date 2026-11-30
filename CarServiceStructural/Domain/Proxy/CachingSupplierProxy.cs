using CarServiceStructural.Domain.Adapter;
using CarServiceStructural.Domain.Models.Parts;

namespace CarServiceStructural.Domain.Proxy;

/// <summary>
/// Proxy: stands in front of a real supplier and has exactly the same interface (IPartsSupplier).
/// Reading a supplier's price list means opening and parsing a whole file (in real life a slow
/// network call), so the proxy remembers every answer, also the "not found" ones.
/// The same part code is asked for only once; the next requests are answered from the cache.
/// </summary>
public class CachingSupplierProxy : IPartsSupplier
{
    private readonly IPartsSupplier _realSupplier;
    private readonly Dictionary<string, SupplierPart?> _cache = new(StringComparer.OrdinalIgnoreCase);

    public CachingSupplierProxy(IPartsSupplier realSupplier)
    {
        _realSupplier = realSupplier ?? throw new ArgumentNullException(nameof(realSupplier));
    }

    public string Name => _realSupplier.Name;

    /// <summary>How many requests really reached the supplier.</summary>
    public int SupplierRequests { get; private set; }

    /// <summary>How many requests were answered from the cache.</summary>
    public int CacheHits { get; private set; }

    public SupplierPart? FindPart(string partCode)
    {
        if (_cache.TryGetValue(partCode, out var cached))
        {
            CacheHits++;
            return cached;
        }

        SupplierRequests++;
        var part = _realSupplier.FindPart(partCode);
        _cache[partCode] = part;
        return part;
    }
}
