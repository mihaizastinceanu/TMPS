using System.Globalization;
using CarServiceStructural.Domain.Models.Parts;
using Microsoft.VisualBasic.FileIO;

namespace CarServiceStructural.Domain.Adapter;

/// <summary>
/// Adapter for the EuroParts price list. The Adaptee is TextFieldParser from the old
/// Microsoft.VisualBasic library (part of .NET, we cannot change it). It knows nothing about parts:
/// it only reads a file line by line and returns every line as an array of strings.
/// The adapter turns that into the IPartsSupplier interface: it searches the rows,
/// converts the price from EUR to MDL and the quantity into "in stock".
/// Expected columns: sku;title;price_eur;qty
/// </summary>
public class CsvSupplierAdapter : IPartsSupplier
{
    private readonly string _csvPath;
    private readonly decimal _eurToMdl;

    public CsvSupplierAdapter(string name, string csvPath, decimal eurToMdl)
    {
        Name = name;
        _csvPath = csvPath;
        _eurToMdl = eurToMdl;
    }

    public string Name { get; }

    public SupplierPart? FindPart(string partCode)
    {
        using var parser = new TextFieldParser(_csvPath);
        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(";");
        parser.HasFieldsEnclosedInQuotes = true;

        parser.ReadFields(); // header line
        while (!parser.EndOfData)
        {
            var fields = parser.ReadFields();
            if (fields is null || fields.Length < 4 || fields[0] != partCode)
                continue;

            var priceEur = decimal.Parse(fields[2], CultureInfo.InvariantCulture);
            var quantity = int.Parse(fields[3], CultureInfo.InvariantCulture);
            return new SupplierPart(partCode, fields[1], Name, Math.Round(priceEur * _eurToMdl, 2), quantity > 0);
        }

        return null;
    }
}
