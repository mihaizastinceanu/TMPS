using CarServiceStructural.Domain.Models.Parts;

namespace CarServiceStructural.Domain.Models.Services;

public class OilChange : RepairService
{
    public OilChange(IEngineOil oil) : base(new IPart[] { oil }) { }

    public override string Name => "Oil Change";
    public override decimal LaborCost => 300.00m;
}

public class BrakeReplacement : RepairService
{
    public BrakeReplacement(IBrakePads pads) : base(new IPart[] { pads }) { }

    public override string Name => "Brake Pads Replacement";
    public override decimal LaborCost => 500.00m;
}

/// <summary>
/// Computer diagnostics. Labor only, no parts.
/// </summary>
public class EngineDiagnostics : RepairService
{
    public EngineDiagnostics() : base(Array.Empty<IPart>()) { }

    public override string Name => "Engine Diagnostics";
    public override decimal LaborCost => 400.00m;
}

/// <summary>
/// Installing a part bought from an external supplier (Lab 2). Labor plus the supplier's price.
/// </summary>
public class PartInstallation : RepairService
{
    private readonly string _partName;

    public PartInstallation(SupplierPart part) : base(new IPart[] { part })
    {
        _partName = part.Name;
    }

    public override string Name => $"Installation: {_partName}";
    public override decimal LaborCost => 250.00m;
}
