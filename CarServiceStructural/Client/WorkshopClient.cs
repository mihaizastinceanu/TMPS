using System.Diagnostics;
using CarServiceStructural.Domain.Adapter;
using CarServiceStructural.Domain.Decorator;
using CarServiceStructural.Domain.Facade;
using CarServiceStructural.Domain.Factory.PartsFactories;
using CarServiceStructural.Domain.Factory.ServiceCreators;
using CarServiceStructural.Domain.Models;
using CarServiceStructural.Domain.Prototype;
using CarServiceStructural.Domain.Registry;

namespace CarServiceStructural.Client;

/// <summary>
/// The only client of the system. It works with abstractions only:
/// IServiceDesk (Facade), IPartsSupplier (Adapter / Proxy) and IWorkItem (Decorator).
/// </summary>
public class WorkshopClient
{
    private readonly IServiceDesk _desk;
    private readonly IReadOnlyList<IPartsSupplier> _suppliers;

    public WorkshopClient(IServiceDesk desk, IReadOnlyList<IPartsSupplier> suppliers)
    {
        _desk = desk;
        _suppliers = suppliers;
    }

    public void Run()
    {
        Console.WriteLine($"=== {WorkshopRegistry.Instance.WorkshopName} ===");
        Console.WriteLine();

        MeasureCache("TB-KIT-01");
        ShowSupplierOffers("TB-KIT-01", "WP-220", "SP-IR4", "AF-110");

        // Lab 1 creational patterns still create the services and packages
        IPartsFactory oem = new OemPartsFactory();
        IPartsFactory aftermarket = new AftermarketPartsFactory();
        var catalog = PackageCatalog.CreateDefault(oem);

        Console.WriteLine("--- Extras on top of services and packages (Decorator) ---");
        IWorkItem plain = catalog.Get("Basic Maintenance");
        IWorkItem washed = new CarWashDecorator(plain);
        IWorkItem washedAndDelivered = new PickupDeliveryDecorator(washed);
        IWorkItem everything = new ExtendedWarrantyDecorator(washedAndDelivered);
        foreach (var item in new[] { plain, washed, washedAndDelivered, everything })
            Console.WriteLine($"{item.Description}: {item.Price:F2} MDL");
        Console.WriteLine();

        Console.WriteLine("--- Orders at the service desk (Facade -> Proxy -> Adapter, Builder, Decorator) ---");
        var loganRequest = new OrderRequest(new Vehicle("Ion Popescu", "Dacia", "Logan", "C AB 123", 2018))
        {
            Mechanic = "Andrei"
        };
        loganRequest.Items.Add(new PickupDeliveryDecorator(new CarWashDecorator(catalog.Get("Basic Maintenance"))));
        loganRequest.PartCodes.Add("TB-KIT-01");

        var corollaRequest = new OrderRequest(new Vehicle("Maria Rusu", "Toyota", "Corolla", "K XY 777", 2021))
        {
            IsUrgent = true
        };
        corollaRequest.Items.Add(new ExtendedWarrantyDecorator(catalog.Get("Full Check")));
        corollaRequest.PartCodes.Add("WP-220");
        corollaRequest.PartCodes.Add("SP-IR4");

        var focusRequest = new OrderRequest(new Vehicle("Elena Ciobanu", "Ford", "Focus", "B CD 456", 2016));
        focusRequest.Items.Add(new BrakeReplacementCreator().PrepareService(aftermarket));
        focusRequest.PartCodes.Add("SP-IR4");
        focusRequest.PartCodes.Add("AF-110");

        var orders = new List<ServiceOrder>();
        foreach (var request in new[] { loganRequest, corollaRequest, focusRequest })
        {
            var order = _desk.OpenOrder(request);
            orders.Add(order);
            PrintOrder(order);
        }

        var octaviaRequest = new OrderRequest(new Vehicle("Victor Lungu", "Skoda", "Octavia", "O EF 789", 2020));
        octaviaRequest.PartCodes.Add("BRK-DISC-9");
        try
        {
            _desk.OpenOrder(octaviaRequest);
        }
        catch (InvalidOperationException error)
        {
            Console.WriteLine($"Order for {octaviaRequest.Vehicle.DisplayName} refused: {error.Message}");
        }
        Console.WriteLine();

        Console.WriteLine("--- Work in the repair bays (Facade -> Object Pool) ---");
        foreach (var order in orders)
        {
            var bay = _desk.StartWork(order);
            Console.WriteLine($"Order #{order.Number} {order.Vehicle.DisplayName} -> bay {bay.Number}");
        }
        Console.WriteLine();
        foreach (var order in orders)
        {
            Console.WriteLine(_desk.FinishWork(order));
            Console.WriteLine();
        }
    }

    /// <summary>
    /// Every supplier is used through the same interface, whatever its file format is.
    /// </summary>
    private void ShowSupplierOffers(params string[] partCodes)
    {
        Console.WriteLine("--- Supplier offers (Adapter: CSV in EUR and XML in bani -> one interface) ---");
        foreach (var code in partCodes)
        {
            Console.WriteLine(code);
            foreach (var supplier in _suppliers)
            {
                var part = supplier.FindPart(code);
                Console.WriteLine(part is null
                    ? $"  {supplier.Name,-10} does not sell it"
                    : $"  {supplier.Name,-10} {part.Name,-32} {part.Price,9:F2} MDL {(part.InStock ? "in stock" : "OUT OF STOCK")}");
            }
        }
        Console.WriteLine();
    }

    /// <summary>
    /// Measures the same request twice: the first one reads the suppliers' files,
    /// the second one is answered by the proxies from their cache.
    /// </summary>
    private void MeasureCache(string partCode)
    {
        Console.WriteLine("--- Measurement (Proxy) ---");
        var timer = Stopwatch.StartNew();
        var offer = _desk.FindBestOffer(partCode);
        var firstMs = timer.Elapsed.TotalMilliseconds;

        timer.Restart();
        _desk.FindBestOffer(partCode);
        var secondMs = timer.Elapsed.TotalMilliseconds;

        Console.WriteLine($"Best offer for {partCode}: {offer.Name} from {offer.Supplier}, {offer.Price:F2} MDL");
        Console.WriteLine($"  first request (files are read):  {firstMs,8:F3} ms");
        Console.WriteLine($"  same request again (from cache): {secondMs,8:F3} ms");
        Console.WriteLine();
    }

    private static void PrintOrder(ServiceOrder order)
    {
        Console.WriteLine($"Order #{order.Number} - {order.Vehicle.DisplayName}, owner {order.Vehicle.OwnerName}");
        foreach (var item in order.Items)
            Console.WriteLine($"  {item.Description}: {item.Price:F2} MDL");
        if (order.Mechanic is not null)
            Console.WriteLine($"  Mechanic: {order.Mechanic}");
        if (order.IsUrgent)
            Console.WriteLine($"  Urgent: +{ServiceOrder.UrgentFeePercent}%");
        Console.WriteLine($"  Total: {order.TotalCost:F2} MDL");
        Console.WriteLine();
    }
}
