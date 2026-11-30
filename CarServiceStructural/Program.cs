using CarServiceStructural.Client;
using CarServiceStructural.Domain.Adapter;
using CarServiceStructural.Domain.Billing;
using CarServiceStructural.Domain.Facade;
using CarServiceStructural.Domain.Pool;
using CarServiceStructural.Domain.Proxy;

// Composition root: the only place that knows the concrete classes.
var dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");
const decimal eurToMdl = 19.50m;

// Adapter (wraps a .NET library class) inside a Proxy (caches the answers)
var euroParts = new CachingSupplierProxy(
    new CsvSupplierAdapter("EuroParts", Path.Combine(dataFolder, "europarts.csv"), eurToMdl));
var moldAuto = new CachingSupplierProxy(
    new XmlSupplierAdapter("MoldAuto", Path.Combine(dataFolder, "moldauto.xml")));

IPartsSupplier[] suppliers = { euroParts, moldAuto };
IServiceDesk desk = new ServiceDeskFacade(suppliers, new RepairBayPool(), new InvoicePrinter());

new WorkshopClient(desk, suppliers).Run();

Console.WriteLine("--- Proxy statistics ---");
foreach (var proxy in new[] { euroParts, moldAuto })
    Console.WriteLine($"{proxy.Name}: {proxy.SupplierRequests} requests reached the supplier, {proxy.CacheHits} answered from the cache");
