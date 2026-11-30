using System.Globalization;
using System.Xml.Linq;
using CarServiceStructural.Domain.Models.Parts;

namespace CarServiceStructural.Domain.Adapter;

/// <summary>
/// Adapter for the MoldAuto catalog. The Adaptee is XDocument from System.Xml.Linq (part of .NET,
/// we cannot change it). It exposes an XML tree of elements and attributes, and MoldAuto keeps
/// prices in bani. The adapter translates this into the IPartsSupplier interface.
/// Expected format: &lt;item code=".." stock=".."&gt;&lt;title/&gt;&lt;price unit="bani"/&gt;&lt;/item&gt;
/// </summary>
public class XmlSupplierAdapter : IPartsSupplier
{
    private readonly string _xmlPath;

    public XmlSupplierAdapter(string name, string xmlPath)
    {
        Name = name;
        _xmlPath = xmlPath;
    }

    public string Name { get; }

    public SupplierPart? FindPart(string partCode)
    {
        var document = XDocument.Load(_xmlPath);
        var item = document.Root?
            .Elements("item")
            .FirstOrDefault(e => (string?)e.Attribute("code") == partCode);
        if (item is null)
            return null;

        var title = (string?)item.Element("title") ?? partCode;
        var bani = long.Parse((string?)item.Element("price") ?? "0", CultureInfo.InvariantCulture);
        var stock = int.Parse((string?)item.Attribute("stock") ?? "0", CultureInfo.InvariantCulture);
        return new SupplierPart(partCode, title, Name, bani / 100m, stock > 0);
    }
}
