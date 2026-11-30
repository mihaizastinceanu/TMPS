# Structural Design Patterns


## Author: Mihail Zastinceanu (FAF-243)

----

## Objectives:

* Explain the intent of each structural pattern and the problem it solves;
* Recognize where a structural pattern fits naturally in a codebase;
* Implement the patterns so that client code depends on abstractions, not concrete classes;
* Show that the design is open to extension: new variants are added without modifying existing classes.


## Theory

Structural design patterns are about **how classes and objects are put together into bigger structures** while keeping those structures flexible. Creational patterns answer "how is an object created", structural patterns answer "how do objects fit together".

| Pattern | Intent | Used here |
|---|---|---|
| Adapter | Make an existing class with an incompatible interface work with your code | yes |
| Bridge | Separate an abstraction from its implementation so both can vary independently | no |
| Composite | Treat single objects and groups of objects the same way through one interface | no |
| Decorator | Add responsibilities to an object at runtime by wrapping it, in any combination | yes |
| Facade | Give one simple interface to a complex subsystem | yes |
| Flyweight | Share common (intrinsic) state between many small objects to save memory | no |
| Proxy | Control access to an object through a stand-in with the same interface | yes |

**Patterns that were not implemented:**
- **Bridge:** two hierarchies are connected by composition instead of inheritance (for example `Notification` × `Channel`: SMS, e-mail). Without it you would need one class for every combination.
- **Composite:** a tree where a leaf and a group implement the same interface. A package that contains services and other packages is the classic case.
- **Flyweight:** a factory hands out shared, immutable objects for the intrinsic state (for example a car model's technical data). The extrinsic state (the plate number) stays outside and is passed in.


## Domain description

The application is the **AutoFix car service center** from Lab 1. Customers bring their cars, choose services and service packages, and the workshop creates orders, puts the cars into a limited number of repair bays and prints invoices.

Lab 2 adds three real needs:

1. **Parts from external suppliers.** Some parts are not kept in the workshop. They are bought from two suppliers that publish their prices in different formats: EuroParts uses a CSV file with prices in **EUR**, and MoldAuto uses an XML catalog with prices in **bani**. → **Adapter**
2. **The suppliers are slow.** Every question means reading and parsing a whole file, which in real life would be a network call. The same part is often asked for many times. → **Proxy** (cache)
3. **Extras on top of the work.** A customer can add a car wash, pick-up and delivery, or an extended warranty to *any* service or package, in any combination. → **Decorator**
4. **Opening an order became complicated.** You have to compare the suppliers, buy the parts, build the order, register it, find a free repair bay and print the invoice. The client should not have to know all of this. → **Facade**

The Lab 1 creational patterns still create the objects that the structural patterns work with. `PackageCatalog` (Prototype) and `RepairServiceCreator` (Factory Method) with `IPartsFactory` (Abstract Factory) create the services and packages that get decorated. `ServiceOrderBuilder` (Builder) builds the order inside the facade and registers it in `WorkshopRegistry` (Singleton). The facade uses `RepairBayPool` (Object Pool) for the repair bays.

### How the patterns interact

One execution path goes through all four structural patterns:

```mermaid
sequenceDiagram
    participant C as WorkshopClient
    participant F as IServiceDesk (ServiceDeskFacade)
    participant P as CachingSupplierProxy
    participant A as CsvSupplierAdapter / XmlSupplierAdapter
    participant L as TextFieldParser / XDocument (.NET)
    participant B as ServiceOrderBuilder (Lab 1)
    C->>F: OpenOrder(request with decorated IWorkItems + part codes)
    loop every part code, every supplier
        F->>P: FindPart(code)
        alt not in cache
            P->>A: FindPart(code)
            A->>L: ReadFields() / Elements("item")
            A-->>P: SupplierPart (in MDL)
        end
        P-->>F: SupplierPart
    end
    F->>B: AddItem(decorated items), AddService(PartInstallation), Build()
    B-->>F: ServiceOrder
    F-->>C: ServiceOrder (TotalCost goes through the decorators)
```

The client knows only `IServiceDesk`, `IPartsSupplier` and `IWorkItem`. The concrete classes are created in one place, [`Program.cs`](CarServiceStructural/Program.cs) (the composition root).

----

## Implementation

### 1. Adapter: suppliers' price lists

**Problem.** The workshop wants to ask every supplier one simple question: "do you have part X, and how much does it cost in MDL?" The suppliers' data is read with .NET library classes that we did not write and cannot change. These are the **Adaptees**:
- `Microsoft.VisualBasic.FileIO.TextFieldParser`, an old VB library class that only returns each line of a file as `string[]`;
- `System.Xml.Linq.XDocument`, which only gives an XML tree of elements and attributes.

Neither knows about parts, MDL or "in stock". Each adapter implements the **Target** interface `IPartsSupplier` and translates the call: it finds the row or element, converts EUR → MDL or bani → MDL, and turns the quantity into `InStock`.

```mermaid
classDiagram
    direction LR
    class IPartsSupplier {
        <<interface>>
        +Name : string
        +FindPart(partCode) SupplierPart?
    }
    class CsvSupplierAdapter {
        -_csvPath : string
        -_eurToMdl : decimal
        +FindPart(partCode) SupplierPart?
    }
    class XmlSupplierAdapter {
        -_xmlPath : string
        +FindPart(partCode) SupplierPart?
    }
    class TextFieldParser {
        <<Adaptee, .NET library>>
        +SetDelimiters(string[])
        +ReadFields() string[]
        +EndOfData : bool
    }
    class XDocument {
        <<Adaptee, .NET library>>
        +Load(path)$ XDocument
        +Root : XElement
    }
    class SupplierPart {
        <<record>>
        +Code, Name, Supplier
        +Price : decimal (MDL)
        +InStock : bool
    }
    class ServiceDeskFacade {
        <<Client of the Target>>
    }
    IPartsSupplier <|.. CsvSupplierAdapter : implements
    IPartsSupplier <|.. XmlSupplierAdapter : implements
    CsvSupplierAdapter ..> TextFieldParser : uses / translates
    XmlSupplierAdapter ..> XDocument : uses / translates
    IPartsSupplier ..> SupplierPart : returns
    ServiceDeskFacade --> IPartsSupplier : has many
```

Snippet: [`Domain/Adapter/CsvSupplierAdapter.cs`](CarServiceStructural/Domain/Adapter/CsvSupplierAdapter.cs)

```csharp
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
```

The caller asks `FindPart(code)` and gets a `SupplierPart` in MDL. All the work of talking to `TextFieldParser` (delimiters, header, string fields, EUR, invariant culture) stays inside the adapter. `XmlSupplierAdapter` does the same with `XDocument` and bani. **Open for extension:** a third supplier with a JSON API only needs a new `JsonSupplierAdapter : IPartsSupplier`. No existing class changes.

**Tests** ([`StructuralPatternsTests.cs`](CarServiceStructural.Tests/StructuralPatternsTests.cs), class `AdapterTests`):

| Test | What it checks |
|---|---|
| `CsvAdapter_TranslatesEurosAndQuantityToTheWorkshopTerms` | 64.90 EUR × 19.50 → 1265.55 MDL; qty 0 → `InStock = false` |
| `CsvAdapter_ReadsDecimalPointEvenWithRomanianCulture` | "64.90" is read correctly even when the PC uses `ro-RO` (decimal comma) |
| `XmlAdapter_TranslatesBaniToLei` | 119000 bani → 1190.00 MDL, stock 0 → not in stock |
| `Adapters_DifferentFormatsAnswerThroughTheSameInterface` | CSV and XML suppliers are used through `IPartsSupplier` in the same loop; unknown code → `null` |


### 2. Proxy: caching supplier proxy

**Problem.** Every `FindPart` call on an adapter opens and parses the supplier's file. The facade asks *every* supplier for *every* part of *every* order, and the same popular parts (spark plugs, timing belt) come up again and again. `CachingSupplierProxy` stands in front of the real supplier, has **the same interface** `IPartsSupplier`, and forwards only the first request for a code. It remembers the answer, also a "not found", and gives it back for the next requests. Nobody using the supplier can tell the difference, apart from the speed.

```mermaid
classDiagram
    direction LR
    class IPartsSupplier {
        <<interface, Subject>>
        +Name : string
        +FindPart(partCode) SupplierPart?
    }
    class CachingSupplierProxy {
        <<Proxy>>
        -_realSupplier : IPartsSupplier
        -_cache : Dictionary~string, SupplierPart?~
        +SupplierRequests : int
        +CacheHits : int
        +FindPart(partCode) SupplierPart?
    }
    class CsvSupplierAdapter {
        <<RealSubject>>
    }
    class XmlSupplierAdapter {
        <<RealSubject>>
    }
    IPartsSupplier <|.. CachingSupplierProxy : implements
    IPartsSupplier <|.. CsvSupplierAdapter : implements
    IPartsSupplier <|.. XmlSupplierAdapter : implements
    CachingSupplierProxy o--> IPartsSupplier : wraps the real subject
```

Snippet: [`Domain/Proxy/CachingSupplierProxy.cs`](CarServiceStructural/Domain/Proxy/CachingSupplierProxy.cs)

```csharp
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
```

The proxy decides whether the real subject is called at all. Because it implements `IPartsSupplier` and holds an `IPartsSupplier`, the facade cannot tell it apart from a real supplier, and it works in front of any adapter, present or future.

**Measurement** (from the demo run):

```
--- Measurement (Proxy) ---
Best offer for TB-KIT-01: Timing belt kit (Contitech) from MoldAuto, 1190.00 MDL
  first request (files are read):    58.761 ms
  same request again (from cache):    0.223 ms
...
--- Proxy statistics ---
EuroParts: 5 requests reached the supplier, 7 answered from the cache
MoldAuto: 5 requests reached the supplier, 7 answered from the cache
```

In the whole demo, 7 of 12 requests to each supplier (58%) never reached the files. The first request time also includes .NET loading the CSV/XML code for the first time. The request counters are the exact evidence.

**Tests** (class `ProxyTests`):

| Test | What it checks |
|---|---|
| `Proxy_ReturnsExactlyWhatTheRealSupplierReturns` | the proxy passes calls through unchanged: same part, same `null`, same `Name` |
| `Proxy_RepeatedRequestDoesNotReachTheRealSupplier` | 5 requests for the same code → the real supplier is called once, 4 cache hits |
| `Proxy_RemembersPartsThatDoNotExistToo` | "not found" is cached as well (also with different letter case) |


### 3. Decorator: extras on services and packages

**Problem.** A customer can add extras to any work item: a car wash, pick-up and delivery, a 24-month warranty, or several of them. Making subclasses for every combination (`OilChangeWithWash`, `FullCheckWithWashAndWarranty`, …) would explode. Instead, each extra is a wrapper with the same interface `IWorkItem` as the thing it wraps. Wrappers can be stacked at runtime in any order.

`IWorkItem` is the **Component**. `RepairService` and `ServicePackage` from Lab 1 are **ConcreteComponents** and implement it explicitly, so their old API did not change. `ServiceOrder` now holds a list of `IWorkItem`, so an order does not care what is inside.

```mermaid
classDiagram
    class IWorkItem {
        <<interface, Component>>
        +Description : string
        +Price : decimal
    }
    class RepairService {
        <<ConcreteComponent>>
        +Name, LaborCost, TotalCost
    }
    class ServicePackage {
        <<ConcreteComponent>>
        +Name, DiscountPercent, TotalCost
    }
    class WorkItemDecorator {
        <<abstract, Decorator>>
        #Inner : IWorkItem
        +Description : string
        +Price : decimal
    }
    class CarWashDecorator {
        +Fee = 150
        +Price = Inner.Price + Fee
    }
    class PickupDeliveryDecorator {
        +Fee = 250
        +Price = Inner.Price + Fee
    }
    class ExtendedWarrantyDecorator {
        +Percent = 10
        +Price = Inner.Price × 1.10
    }
    class ServiceOrder {
        +Items : IReadOnlyList~IWorkItem~
        +TotalCost : decimal
    }
    IWorkItem <|.. RepairService
    IWorkItem <|.. ServicePackage
    IWorkItem <|.. WorkItemDecorator
    WorkItemDecorator o--> IWorkItem : wraps
    WorkItemDecorator <|-- CarWashDecorator
    WorkItemDecorator <|-- PickupDeliveryDecorator
    WorkItemDecorator <|-- ExtendedWarrantyDecorator
    ServiceOrder o--> IWorkItem : items
```

Snippet: [`Domain/Decorator/WorkItemDecorator.cs`](CarServiceStructural/Domain/Decorator/WorkItemDecorator.cs) and [`WorkItemExtras.cs`](CarServiceStructural/Domain/Decorator/WorkItemExtras.cs)

```csharp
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

public class CarWashDecorator : WorkItemDecorator
{
    public const decimal Fee = 150.00m;

    public CarWashDecorator(IWorkItem inner) : base(inner) { }

    public override string Description => $"{Inner.Description} + car wash";
    public override decimal Price => Inner.Price + Fee;
}
```

Each decorator calls the wrapped object (`Inner.Price`) and adds its own part. Because a decorator *is* an `IWorkItem`, it can wrap another decorator. That is how the client builds `new PickupDeliveryDecorator(new CarWashDecorator(catalog.Get("Basic Maintenance")))`. **Open for extension:** a new extra, for example `InteriorCleaningDecorator`, is one new class.

**Tests** (class `DecoratorTests`):

| Test | What it checks |
|---|---|
| `Decorator_FlatExtrasGiveTheSameResultInAnyOrder` | wash→delivery and delivery→wash both give 400 + 150 + 250 |
| `Decorator_WarrantyCoversOnlyWhatItWraps` | warranty(wash(x)) = 605, wash(warranty(x)) = 590: the percentage applies to what is inside it |
| `Decorator_SameExtraCanBeStackedAndDescriptionListsEveryExtra` | the same decorator can wrap twice; the description lists every extra |
| `Decorator_DecoratedPackageIsUsedByTheOrderLikeAPlainItem` | a decorated package and a plain service sit in one order; total = 610 + 400 |


### 4. Facade: the service desk

**Problem.** Opening an order now touches many subsystems: suppliers (through proxies and adapters), `PartInstallation`, `ServiceOrderBuilder`, `WorkshopRegistry`, `RepairBayPool` and `InvoicePrinter`, and they must be called in the right order. Parts are bought first, so a missing part does not leave a half-created order. `IServiceDesk` gives the client four simple operations: `FindBestOffer`, `OpenOrder`, `StartWork` and `FinishWork`. The facade has **no business rules of its own**. It only calls the subsystems in order and passes data between them, so it does not become a god class.

```mermaid
classDiagram
    class WorkshopClient {
        -_desk : IServiceDesk
    }
    class IServiceDesk {
        <<interface, Facade>>
        +FindBestOffer(partCode) SupplierPart
        +OpenOrder(OrderRequest) ServiceOrder
        +StartWork(ServiceOrder) RepairBay
        +FinishWork(ServiceOrder) string
    }
    class ServiceDeskFacade {
        -_suppliers : IReadOnlyList~IPartsSupplier~
        -_bays : RepairBayPool
        -_printer : InvoicePrinter
        -_occupiedBays : Dictionary~ServiceOrder, RepairBay~
    }
    class OrderRequest {
        +Vehicle
        +Items : List~IWorkItem~
        +PartCodes : List~string~
        +Mechanic, IsUrgent
    }
    class IPartsSupplier { <<subsystem>> }
    class ServiceOrderBuilder { <<subsystem, Builder>> }
    class RepairBayPool { <<subsystem, Object Pool>> }
    class InvoicePrinter { <<subsystem>> }
    class PartInstallation { <<RepairService>> }
    WorkshopClient --> IServiceDesk : uses
    IServiceDesk <|.. ServiceDeskFacade
    IServiceDesk ..> OrderRequest
    ServiceDeskFacade --> IPartsSupplier
    ServiceDeskFacade ..> ServiceOrderBuilder : creates
    ServiceDeskFacade ..> PartInstallation : creates
    ServiceDeskFacade --> RepairBayPool
    ServiceDeskFacade --> InvoicePrinter
```

Snippet: [`Domain/Facade/ServiceDeskFacade.cs`](CarServiceStructural/Domain/Facade/ServiceDeskFacade.cs)

```csharp
public SupplierPart FindBestOffer(string partCode)
{
    return _suppliers
               .Select(supplier => supplier.FindPart(partCode))
               .Where(part => part is { InStock: true })
               .MinBy(part => part!.Price)
           ?? throw new InvalidOperationException($"No supplier has part {partCode} in stock.");
}

public ServiceOrder OpenOrder(OrderRequest request)
{
    // 1. buy the parts first: if one is missing, no order is created
    var parts = request.PartCodes.Select(FindBestOffer).ToList();

    // 2. build the order (Builder from Lab 1, which also registers it in the Singleton registry)
    var builder = new ServiceOrderBuilder().ForVehicle(request.Vehicle);
    foreach (var item in request.Items)
        builder.AddItem(item);
    foreach (var part in parts)
        builder.AddService(new PartInstallation(part));
    if (request.Mechanic is not null)
        builder.AssignMechanic(request.Mechanic);
    if (request.IsUrgent)
        builder.MarkUrgent();

    return builder.Build();
}
```

From the client's side, opening an order is one call: `_desk.OpenOrder(request)`. All the coordination is hidden behind `IServiceDesk`. The facade receives its suppliers as `IEnumerable<IPartsSupplier>`, so adding a supplier, or a proxy in front of one, is only a change in `Program.cs`.

**Tests** (class `FacadeTests`, with a stub supplier `CountingSupplier`):

| Test | What it checks |
|---|---|
| `Facade_PicksTheCheapestOfferThatIsInStock` | asks every supplier, ignores the cheapest one because it is out of stock, takes the next cheapest |
| `Facade_MissingPart_AsksSuppliersFirstAndCreatesNoOrder` | order of calls: suppliers are asked first; on a missing part nothing is registered |
| `Facade_FullVisit_BuysPartBuildsOrderUsesBayAndPrintsInvoice` | open → start (one bay taken) → finish (bay free again) → invoice with the right total 1800.00 |
| `Facade_FinishingWorkThatWasNotStarted_Throws` | `FinishWork` before `StartWork` is refused |

### Test run

```
> dotnet test --logger "console;verbosity=normal"
Passed CarServiceStructural.Tests.AdapterTests.CsvAdapter_TranslatesEurosAndQuantityToTheWorkshopTerms
Passed CarServiceStructural.Tests.AdapterTests.CsvAdapter_ReadsDecimalPointEvenWithRomanianCulture
Passed CarServiceStructural.Tests.AdapterTests.XmlAdapter_TranslatesBaniToLei
Passed CarServiceStructural.Tests.AdapterTests.Adapters_DifferentFormatsAnswerThroughTheSameInterface
Passed CarServiceStructural.Tests.ProxyTests.Proxy_ReturnsExactlyWhatTheRealSupplierReturns
Passed CarServiceStructural.Tests.ProxyTests.Proxy_RepeatedRequestDoesNotReachTheRealSupplier
Passed CarServiceStructural.Tests.ProxyTests.Proxy_RemembersPartsThatDoNotExistToo
Passed CarServiceStructural.Tests.DecoratorTests.Decorator_FlatExtrasGiveTheSameResultInAnyOrder
Passed CarServiceStructural.Tests.DecoratorTests.Decorator_WarrantyCoversOnlyWhatItWraps
Passed CarServiceStructural.Tests.DecoratorTests.Decorator_SameExtraCanBeStackedAndDescriptionListsEveryExtra
Passed CarServiceStructural.Tests.DecoratorTests.Decorator_DecoratedPackageIsUsedByTheOrderLikeAPlainItem
Passed CarServiceStructural.Tests.FacadeTests.Facade_PicksTheCheapestOfferThatIsInStock
Passed CarServiceStructural.Tests.FacadeTests.Facade_MissingPart_AsksSuppliersFirstAndCreatesNoOrder
Passed CarServiceStructural.Tests.FacadeTests.Facade_FullVisit_BuysPartBuildsOrderUsesBayAndPrintsInvoice
Passed CarServiceStructural.Tests.FacadeTests.Facade_FinishingWorkThatWasNotStarted_Throws
... (+16 creational pattern tests from Lab 1)

Passed!  - Failed: 0, Passed: 31, Skipped: 0, Total: 31
```

----

## Results

Part of the output of `dotnet run --project CarServiceStructural`:

```
--- Supplier offers (Adapter: CSV in EUR and XML in bani -> one interface) ---
TB-KIT-01
  EuroParts  Timing belt kit (Gates)            1265.55 MDL in stock
  MoldAuto   Timing belt kit (Contitech)        1190.00 MDL in stock
WP-220
  EuroParts  Water pump (SKF)                    945.75 MDL OUT OF STOCK
  MoldAuto   Water pump (Hepu)                   980.00 MDL in stock
...
--- Extras on top of services and packages (Decorator) ---
Basic Maintenance package (-10%): 1278.00 MDL
Basic Maintenance package (-10%) + car wash: 1428.00 MDL
Basic Maintenance package (-10%) + car wash + pick-up and delivery: 1678.00 MDL
Basic Maintenance package (-10%) + car wash + pick-up and delivery + 24-month warranty: 1845.80 MDL

--- Orders at the service desk (Facade -> Proxy -> Adapter, Builder, Decorator) ---
Order #2 - Toyota Corolla (K XY 777), owner Maria Rusu
  Full Check package (-15%) + 24-month warranty: 2870.45 MDL
  Installation: Water pump (Hepu): 1230.00 MDL
  Installation: Iridium spark plugs x4 (NGK): 952.00 MDL
  Urgent: +20%
  Total: 6062.94 MDL
...
Order for Skoda Octavia (O EF 789) refused: No supplier has part BRK-DISC-9 in stock.

--- Work in the repair bays (Facade -> Object Pool) ---
Order #1 Dacia Logan (C AB 123) -> bay 1
...
Invoice for order #1, Dacia Logan (C AB 123), Ion Popescu
  Basic Maintenance package (-10%) + car wash + pick-up and delivery        1678.00 MDL
  Installation: Timing belt kit (Contitech)                                 1440.00 MDL
  TOTAL                                                                     3118.00 MDL
```

The water pump shows the facade and the adapters working together. EuroParts is cheaper but has 0 in stock, so the facade buys it from MoldAuto. The spark plugs are cheaper at EuroParts after the EUR → MDL conversion, so they come from there.


## Conclusions

In this laboratory work I extended the car service center with four structural patterns that work together in one flow. The client calls the **Facade**. The facade asks the suppliers through caching **Proxies**, which reach the **Adapters** over .NET library classes, and builds the order with the Lab 1 **Builder** from work items wrapped in **Decorators**. The client depends only on `IServiceDesk`, `IPartsSupplier` and `IWorkItem`. Every new variant (a supplier, an extra, a proxy) is a new class plus one line in `Program.cs`.

**What was harder than expected:**
- *Fitting the Decorator into the existing model.* In Lab 1 an order held two separate lists, `RepairService` and `ServicePackage`. A decorated item is neither of them, so the order had to switch to one `IWorkItem` list. I implemented `IWorkItem` explicitly in the two old classes, so their old API and the Lab 1 tests did not change.
- *Order of decorators.* Flat extras commute, but a percentage extra (warranty) does not. Its price depends on what it wraps. This is not a bug, but it had to be decided and tested on purpose.
- *A real adapter.* Adapting my own class would not show a real incompatibility. `TextFieldParser` and `XDocument` gave real problems to solve: plain string arrays, EUR and bani, and the decimal point under a Romanian culture.
- *Keeping the facade thin.* It was tempting to put the "cheapest supplier" logic and the invoice formatting into the facade. The invoice went into its own `InvoicePrinter`.

**What I would design differently:**
- The proxy cache never expires. A real workshop would need a time limit (for example 1 hour), because supplier prices and stock change.
- `OrderRequest` would be better as an immutable object built by a builder, because now the client fills public lists.
- The facade uses the concrete `RepairBayPool` and `InvoicePrinter`. Interfaces for them would make the facade tests even more isolated.
