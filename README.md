# Lab 2: Structural Design Patterns

**Course:** TMPS, Technical University of Moldova (UTM)
**Author:** Mihail Zastinceanu, FAF-243
**Language / platform:** C# 12, .NET 8, console application

The car service center from Lab 1 is extended with four structural design patterns:
**Adapter**, **Proxy**, **Decorator** and **Facade**. The patterns work together in one flow:

```
WorkshopClient -> IServiceDesk (Facade) -> CachingSupplierProxy (Proxy) -> Csv/XmlSupplierAdapter (Adapter) -> TextFieldParser / XDocument
                                        -> ServiceOrderBuilder (Builder, Lab 1) -> order of IWorkItem (Decorator)
```

The full lab report (theory, UML class diagrams, code snippets, tests, conclusions) is in **[REPORT.md](REPORT.md)**.

## Requirements

- .NET 8 SDK (`dotnet --version` should print 8.x or newer)
- No external NuGet packages in the application. The test project uses xUnit.

## Build and run

Run the commands from the repository root (the folder that contains `CarServiceStructural.sln`):

```
git checkout lab-2
dotnet build
dotnet run --project CarServiceStructural
```

## Run the unit tests (one command)

```
dotnet test
```

For the name of every test: `dotnet test --logger "console;verbosity=normal"`

## Project structure

```
CarServiceStructural/
├── Client/
│   └── WorkshopClient.cs            the only client, uses abstractions only
├── Data/
│   ├── europarts.csv                EuroParts price list (prices in EUR)
│   └── moldauto.xml                 MoldAuto catalog (prices in bani)
├── Domain/
│   ├── Adapter/                     Adapter    (Lab 2)  IPartsSupplier, CsvSupplierAdapter, XmlSupplierAdapter
│   ├── Proxy/                       Proxy      (Lab 2)  CachingSupplierProxy
│   ├── Decorator/                   Decorator  (Lab 2)  WorkItemDecorator + 3 extras
│   ├── Facade/                      Facade     (Lab 2)  IServiceDesk, ServiceDeskFacade, OrderRequest
│   ├── Billing/                     InvoicePrinter (subsystem behind the facade)
│   ├── Models/                      Vehicle, IWorkItem, ServiceOrder, services, parts, packages
│   ├── Builder/                     Builder          (Lab 1)
│   ├── Factory/                     Abstract Factory, Factory Method (Lab 1)
│   ├── Prototype/                   Prototype        (Lab 1)
│   ├── Registry/                    Singleton        (Lab 1)
│   └── Pool/                        Object Pool      (Lab 1)
└── Program.cs                       composition root: creates the objects and starts the client
CarServiceStructural.Tests/
├── StructuralPatternsTests.cs       15 tests for Lab 2
└── CreationalPatternsTests.cs       16 tests kept from Lab 1
```
