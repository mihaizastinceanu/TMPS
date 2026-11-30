using System.Globalization;
using CarServiceStructural.Domain.Adapter;
using CarServiceStructural.Domain.Billing;
using CarServiceStructural.Domain.Builder;
using CarServiceStructural.Domain.Decorator;
using CarServiceStructural.Domain.Facade;
using CarServiceStructural.Domain.Models;
using CarServiceStructural.Domain.Models.Parts;
using CarServiceStructural.Domain.Models.Services;
using CarServiceStructural.Domain.Pool;
using CarServiceStructural.Domain.Proxy;
using CarServiceStructural.Domain.Registry;

namespace CarServiceStructural.Tests;

public class DecoratorTests
{
    // Engine Diagnostics: 400 MDL, labor only
    private static IWorkItem Diagnostics() => new EngineDiagnostics();

    [Fact]
    public void Decorator_FlatExtrasGiveTheSameResultInAnyOrder()
    {
        IWorkItem washThenDelivery = new PickupDeliveryDecorator(new CarWashDecorator(Diagnostics()));
        IWorkItem deliveryThenWash = new CarWashDecorator(new PickupDeliveryDecorator(Diagnostics()));

        Assert.Equal(400m + 150m + 250m, washThenDelivery.Price);
        Assert.Equal(washThenDelivery.Price, deliveryThenWash.Price);
    }

    [Fact]
    public void Decorator_WarrantyCoversOnlyWhatItWraps()
    {
        IWorkItem warrantyOnWashedCar = new ExtendedWarrantyDecorator(new CarWashDecorator(Diagnostics()));
        IWorkItem washAfterWarranty = new CarWashDecorator(new ExtendedWarrantyDecorator(Diagnostics()));

        Assert.Equal((400m + 150m) * 1.10m, warrantyOnWashedCar.Price); // 605
        Assert.Equal(400m * 1.10m + 150m, washAfterWarranty.Price);     // 590
    }

    [Fact]
    public void Decorator_SameExtraCanBeStackedAndDescriptionListsEveryExtra()
    {
        IWorkItem item = new CarWashDecorator(new CarWashDecorator(Diagnostics()));

        Assert.Equal(700m, item.Price);
        Assert.Equal("Engine Diagnostics + car wash + car wash", item.Description);
    }

    [Fact]
    public void Decorator_DecoratedPackageIsUsedByTheOrderLikeAPlainItem()
    {
        var package = new ServicePackage("Promo", 10m, new[] { new EngineDiagnostics() }); // 360
        IWorkItem decorated = new PickupDeliveryDecorator(package);

        var order = new ServiceOrderBuilder()
            .ForVehicle(new Vehicle("Test", "Dacia", "Logan", "T 001", 2018))
            .AddItem(decorated)
            .AddService(new EngineDiagnostics())
            .Build();

        Assert.Equal(360m + 250m + 400m, order.TotalCost);
    }
}

public class AdapterTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "tmps-lab2-" + Guid.NewGuid().ToString("N"));
    private readonly string _csvPath;
    private readonly string _xmlPath;

    public AdapterTests()
    {
        Directory.CreateDirectory(_folder);
        _csvPath = Path.Combine(_folder, "prices.csv");
        _xmlPath = Path.Combine(_folder, "catalog.xml");
        File.WriteAllText(_csvPath, "sku;title;price_eur;qty\nTB-KIT-01;Timing belt kit;64.90;5\nWP-220;Water pump;48.50;0\n");
        File.WriteAllText(_xmlPath,
            "<catalog><item code=\"TB-KIT-01\" stock=\"2\"><title>Timing belt kit</title><price unit=\"bani\">119000</price></item>" +
            "<item code=\"WP-220\" stock=\"0\"><title>Water pump</title><price unit=\"bani\">98050</price></item></catalog>");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void CsvAdapter_TranslatesEurosAndQuantityToTheWorkshopTerms()
    {
        IPartsSupplier supplier = new CsvSupplierAdapter("EuroParts", _csvPath, eurToMdl: 19.50m);

        var belt = supplier.FindPart("TB-KIT-01");
        var pump = supplier.FindPart("WP-220");

        Assert.Equal(new SupplierPart("TB-KIT-01", "Timing belt kit", "EuroParts", 1265.55m, true), belt);
        Assert.False(pump!.InStock);
    }

    [Fact]
    public void CsvAdapter_ReadsDecimalPointEvenWithRomanianCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("ro-RO"); // decimal separator is ','
        try
        {
            var part = new CsvSupplierAdapter("EuroParts", _csvPath, 1m).FindPart("TB-KIT-01");
            Assert.Equal(64.90m, part!.Price);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void XmlAdapter_TranslatesBaniToLei()
    {
        IPartsSupplier supplier = new XmlSupplierAdapter("MoldAuto", _xmlPath);

        Assert.Equal(1190.00m, supplier.FindPart("TB-KIT-01")!.Price);
        Assert.Equal(980.50m, supplier.FindPart("WP-220")!.Price);
        Assert.False(supplier.FindPart("WP-220")!.InStock);
    }

    [Fact]
    public void Adapters_DifferentFormatsAnswerThroughTheSameInterface()
    {
        IPartsSupplier[] suppliers =
        {
            new CsvSupplierAdapter("EuroParts", _csvPath, 19.50m),
            new XmlSupplierAdapter("MoldAuto", _xmlPath)
        };

        foreach (var supplier in suppliers)
        {
            Assert.Equal("Timing belt kit", supplier.FindPart("TB-KIT-01")!.Name);
            Assert.Null(supplier.FindPart("NO-SUCH-PART"));
        }
    }
}

public class ProxyTests
{
    [Fact]
    public void Proxy_ReturnsExactlyWhatTheRealSupplierReturns()
    {
        var real = new CountingSupplier();
        IPartsSupplier proxy = new CachingSupplierProxy(real);

        Assert.Equal(real.FindPart("TB-KIT-01"), proxy.FindPart("TB-KIT-01"));
        Assert.Null(proxy.FindPart("UNKNOWN"));
        Assert.Equal(real.Name, proxy.Name);
    }

    [Fact]
    public void Proxy_RepeatedRequestDoesNotReachTheRealSupplier()
    {
        var real = new CountingSupplier();
        var proxy = new CachingSupplierProxy(real);

        for (var i = 0; i < 5; i++)
            proxy.FindPart("TB-KIT-01");

        Assert.Equal(1, real.Calls);
        Assert.Equal(1, proxy.SupplierRequests);
        Assert.Equal(4, proxy.CacheHits);
    }

    [Fact]
    public void Proxy_RemembersPartsThatDoNotExistToo()
    {
        var real = new CountingSupplier();
        var proxy = new CachingSupplierProxy(real);

        proxy.FindPart("UNKNOWN");
        proxy.FindPart("unknown");

        Assert.Equal(1, real.Calls);
    }
}

public class FacadeTests
{
    private static Vehicle NewVehicle() => new("Facade Test", "Ford", "Focus", "F " + Guid.NewGuid().ToString("N")[..4], 2016);

    [Fact]
    public void Facade_PicksTheCheapestOfferThatIsInStock()
    {
        var expensive = new CountingSupplier("A", price: 900m, inStock: true);
        var cheapButMissing = new CountingSupplier("B", price: 500m, inStock: false);
        var cheap = new CountingSupplier("C", price: 700m, inStock: true);
        IServiceDesk desk = new ServiceDeskFacade(new IPartsSupplier[] { expensive, cheapButMissing, cheap }, new RepairBayPool(), new InvoicePrinter());

        var offer = desk.FindBestOffer("TB-KIT-01");

        Assert.Equal("C", offer.Supplier);
        Assert.Equal(1, expensive.Calls);
        Assert.Equal(1, cheapButMissing.Calls);
    }

    [Fact]
    public void Facade_MissingPart_AsksSuppliersFirstAndCreatesNoOrder()
    {
        var supplier = new CountingSupplier();
        IServiceDesk desk = new ServiceDeskFacade(new[] { supplier }, new RepairBayPool(), new InvoicePrinter());
        var request = new OrderRequest(NewVehicle());
        request.Items.Add(new EngineDiagnostics());
        request.PartCodes.Add("UNKNOWN");

        Assert.Throws<InvalidOperationException>(() => desk.OpenOrder(request));

        Assert.Equal(1, supplier.Calls);
        Assert.DoesNotContain(WorkshopRegistry.Instance.Orders, o => o.Vehicle == request.Vehicle);
    }

    [Fact]
    public void Facade_FullVisit_BuysPartBuildsOrderUsesBayAndPrintsInvoice()
    {
        var bays = new RepairBayPool();
        IServiceDesk desk = new ServiceDeskFacade(new[] { new CountingSupplier(price: 1000m) }, bays, new InvoicePrinter());
        var request = new OrderRequest(NewVehicle());
        request.Items.Add(new CarWashDecorator(new EngineDiagnostics()));
        request.PartCodes.Add("TB-KIT-01");

        var order = desk.OpenOrder(request);
        Assert.Contains(order, WorkshopRegistry.Instance.Orders);
        Assert.Equal(550m + 250m + 1000m, order.TotalCost); // item + installation labor + part

        var bay = desk.StartWork(order);
        Assert.Same(order, bay.CurrentOrder);
        Assert.Equal(2, bays.FreeBays);

        var invoice = desk.FinishWork(order);
        Assert.Equal(3, bays.FreeBays);
        Assert.Contains("1800.00 MDL", invoice);
    }

    [Fact]
    public void Facade_FinishingWorkThatWasNotStarted_Throws()
    {
        IServiceDesk desk = new ServiceDeskFacade(new[] { new CountingSupplier() }, new RepairBayPool(), new InvoicePrinter());
        var request = new OrderRequest(NewVehicle());
        request.Items.Add(new EngineDiagnostics());
        var order = desk.OpenOrder(request);

        Assert.Throws<InvalidOperationException>(() => desk.FinishWork(order));
    }
}

/// <summary>
/// Stub supplier: sells only TB-KIT-01 and counts how many times it was asked.
/// </summary>
internal class CountingSupplier : IPartsSupplier
{
    private readonly decimal _price;
    private readonly bool _inStock;

    public CountingSupplier(string name = "Stub", decimal price = 1000m, bool inStock = true)
    {
        Name = name;
        _price = price;
        _inStock = inStock;
    }

    public string Name { get; }
    public int Calls { get; private set; }

    public SupplierPart? FindPart(string partCode)
    {
        Calls++;
        return partCode == "TB-KIT-01" ? new SupplierPart(partCode, "Timing belt kit", Name, _price, _inStock) : null;
    }
}
