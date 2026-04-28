// Лабораторна робота 5 — Поведінкові патерни
// Тема: Система обробки заявок служби підтримки
// Патерни: Iterator + State + Chain of Responsibility (3-й рівень)

using System;
using System.Collections;
using System.Collections.Generic;

// ======================================================
// ПАТЕРН 1: ІТЕРАТОР (Iterator)
// Перебір товарів у каталозі різними способами
// ======================================================

class Product
{
    public string Name  { get; }
    public string Category { get; }
    public decimal Price { get; }

    public Product(string name, string category, decimal price)
    {
        Name     = name;
        Category = category;
        Price    = price;
    }

    public override string ToString() => $"{Name} ({Category}) — {Price:C}";
}

class ProductCatalog : IEnumerable<Product>
{
    private readonly List<Product> _products = new();

    public void Add(Product p) => _products.Add(p);

    // Стандартний ітератор (по порядку)
    public IEnumerator<Product> GetEnumerator() => _products.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    // Ітератор за категорією
    public IEnumerable<Product> ByCategory(string category)
    {
        foreach (var p in _products)
            if (p.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                yield return p;
    }

    // Ітератор за ціною (від дорогого до дешевого)
    public IEnumerable<Product> ByPriceDescending()
    {
        var sorted = new List<Product>(_products);
        sorted.Sort((a, b) => b.Price.CompareTo(a.Price));
        foreach (var p in sorted)
            yield return p;
    }

    // Ітератор в межах бюджету
    public IEnumerable<Product> UnderBudget(decimal maxPrice)
    {
        foreach (var p in _products)
            if (p.Price <= maxPrice)
                yield return p;
    }
}

// ======================================================
// ПАТЕРН 2: СТАН (State)
// Статус заявки на повернення товару
// ======================================================

// Інтерфейс стану
interface IReturnState
{
    void Submit(ReturnRequest request);
    void Approve(ReturnRequest request);
    void Reject(ReturnRequest request);
    void Refund(ReturnRequest request);
    string StatusName { get; }
}

// Клас заявки (контекст)
class ReturnRequest
{
    public string Id { get; }
    public string Product { get; }
    public decimal Amount { get; }
    private IReturnState _state;

    public ReturnRequest(string id, string product, decimal amount)
    {
        Id      = id;
        Product = product;
        Amount  = amount;
        _state  = new DraftState();
    }

    public void SetState(IReturnState state)
    {
        Console.WriteLine($"  Статус змінено: {_state.StatusName} -> {state.StatusName}");
        _state = state;
    }

    public string CurrentStatus => _state.StatusName;

    public void Submit() => _state.Submit(this);
    public void Approve() => _state.Approve(this);
    public void Reject()  => _state.Reject(this);
    public void Refund()  => _state.Refund(this);
}

// Конкретні стани
class DraftState : IReturnState
{
    public string StatusName => "Чернетка";

    public void Submit(ReturnRequest r)
    {
        Console.WriteLine($"  Заявку {r.Id} подано на розгляд");
        r.SetState(new PendingState());
    }

    public void Approve(ReturnRequest r) =>
        Console.WriteLine("  Не можна схвалити — заявку ще не подано");

    public void Reject(ReturnRequest r) =>
        Console.WriteLine("  Не можна відхилити — заявку ще не подано");

    public void Refund(ReturnRequest r) =>
        Console.WriteLine("  Не можна повернути кошти — заявку ще не подано");
}

class PendingState : IReturnState
{
    public string StatusName => "На розгляді";

    public void Submit(ReturnRequest r) =>
        Console.WriteLine("  Заявку вже подано — очікує розгляду");

    public void Approve(ReturnRequest r)
    {
        Console.WriteLine($"  Заявку {r.Id} схвалено менеджером");
        r.SetState(new ApprovedState());
    }

    public void Reject(ReturnRequest r)
    {
        Console.WriteLine($"  Заявку {r.Id} відхилено — причина: товар використовувався");
        r.SetState(new RejectedState());
    }

    public void Refund(ReturnRequest r) =>
        Console.WriteLine("  Не можна повернути кошти — заявку ще не схвалено");
}

class ApprovedState : IReturnState
{
    public string StatusName => "Схвалено";

    public void Submit(ReturnRequest r) =>
        Console.WriteLine("  Заявка вже опрацьована");

    public void Approve(ReturnRequest r) =>
        Console.WriteLine("  Заявку вже схвалено");

    public void Reject(ReturnRequest r) =>
        Console.WriteLine("  Не можна відхилити схвалену заявку");

    public void Refund(ReturnRequest r)
    {
        Console.WriteLine($"  Повернення {r.Amount:C} клієнту для заявки {r.Id}... OK");
        r.SetState(new RefundedState());
    }
}

class RejectedState : IReturnState
{
    public string StatusName => "Відхилено";

    public void Submit(ReturnRequest r) =>
        Console.WriteLine("  Заявку відхилено — подайте нову");

    public void Approve(ReturnRequest r) =>
        Console.WriteLine("  Не можна схвалити відхилену заявку");

    public void Reject(ReturnRequest r) =>
        Console.WriteLine("  Заявку вже відхилено");

    public void Refund(ReturnRequest r) =>
        Console.WriteLine("  Кошти не повертаються — заявку відхилено");
}

class RefundedState : IReturnState
{
    public string StatusName => "Повернуто кошти";

    public void Submit(ReturnRequest r) =>
        Console.WriteLine("  Заявку вже закрито");

    public void Approve(ReturnRequest r) =>
        Console.WriteLine("  Заявку вже закрито");

    public void Reject(ReturnRequest r) =>
        Console.WriteLine("  Заявку вже закрито");

    public void Refund(ReturnRequest r) =>
        Console.WriteLine("  Кошти вже повернуто");
}

// ======================================================
// ПАТЕРН 3: ЛАНЦЮЖОК ОБОВʼЯЗКІВ (Chain of Responsibility)
// Обробка запиту на знижку різними рівнями менеджерів
// ======================================================

class DiscountRequest
{
    public string CustomerName { get; }
    public decimal OrderAmount { get; }
    public decimal RequestedDiscountPercent { get; }

    public DiscountRequest(string customer, decimal amount, decimal discountPct)
    {
        CustomerName              = customer;
        OrderAmount               = amount;
        RequestedDiscountPercent  = discountPct;
    }
}

abstract class DiscountHandler
{
    protected DiscountHandler _next;

    public DiscountHandler SetNext(DiscountHandler next)
    {
        _next = next;
        return next;
    }

    public abstract void Handle(DiscountRequest request);
}

class SalesRepHandler : DiscountHandler
{
    // Може дати до 5%
    public override void Handle(DiscountRequest request)
    {
        if (request.RequestedDiscountPercent <= 5)
        {
            Console.WriteLine($"  [Менеджер продажів] Схвалює {request.RequestedDiscountPercent}% знижку " +
                              $"для {request.CustomerName} — в межах повноважень");
        }
        else
        {
            Console.WriteLine($"  [Менеджер продажів] {request.RequestedDiscountPercent}% — перевищує мій ліміт (5%), передаю далі...");
            _next?.Handle(request);
        }
    }
}

class RegionalManagerHandler : DiscountHandler
{
    // Може дати до 15%
    public override void Handle(DiscountRequest request)
    {
        if (request.RequestedDiscountPercent <= 15)
        {
            Console.WriteLine($"  [Регіональний менеджер] Схвалює {request.RequestedDiscountPercent}% знижку " +
                              $"для {request.CustomerName} — в межах повноважень");
        }
        else
        {
            Console.WriteLine($"  [Регіональний менеджер] {request.RequestedDiscountPercent}% — перевищує мій ліміт (15%), передаю далі...");
            _next?.Handle(request);
        }
    }
}

class DirectorHandler : DiscountHandler
{
    // Може дати до 30%
    public override void Handle(DiscountRequest request)
    {
        if (request.RequestedDiscountPercent <= 30)
        {
            decimal saved = request.OrderAmount * request.RequestedDiscountPercent / 100;
            Console.WriteLine($"  [Директор] Схвалює {request.RequestedDiscountPercent}% знижку " +
                              $"для {request.CustomerName} (економія: {saved:C})");
        }
        else
        {
            Console.WriteLine($"  [Директор] {request.RequestedDiscountPercent}% — перевищує максимально дозволену знижку (30%). ВІДМОВА.");
        }
    }
}

// ======================================================
// ДЕМОНСТРАЦІЯ
// ======================================================

class Program
{
    static void Main()
    {
        Console.WriteLine("=== ЛР 5: Iterator + State + Chain of Responsibility ===\n");

        // --- Iterator ---
        Console.WriteLine("--- Ітератор (Iterator) ---");
        var catalog = new ProductCatalog();
        catalog.Add(new Product("Ноутбук Dell",    "Електроніка", 35000m));
        catalog.Add(new Product("iPhone 15",        "Електроніка", 42000m));
        catalog.Add(new Product("Футболка Nike",    "Одяг",        800m));
        catalog.Add(new Product("Джинси Levi's",   "Одяг",        2500m));
        catalog.Add(new Product("Кросівки Adidas",  "Взуття",      3200m));
        catalog.Add(new Product("Навушники Sony",   "Електроніка", 5500m));

        Console.WriteLine("Всі товари (за порядком):");
        foreach (var p in catalog)
            Console.WriteLine($"  {p}");

        Console.WriteLine("\nТільки електроніка:");
        foreach (var p in catalog.ByCategory("Електроніка"))
            Console.WriteLine($"  {p}");

        Console.WriteLine("\nВід дорогого до дешевого:");
        foreach (var p in catalog.ByPriceDescending())
            Console.WriteLine($"  {p}");

        Console.WriteLine("\nТовари до 5000 грн:");
        foreach (var p in catalog.UnderBudget(5000m))
            Console.WriteLine($"  {p}");

        // --- State ---
        Console.WriteLine("\n--- Стан (State) ---");
        var returnReq = new ReturnRequest("RET-001", "Ноутбук Dell", 35000m);
        Console.WriteLine($"Поточний статус: {returnReq.CurrentStatus}");

        returnReq.Approve(); // помилка — ще не подано
        returnReq.Submit();
        returnReq.Refund();  // помилка — ще не схвалено
        returnReq.Approve();
        returnReq.Refund();
        returnReq.Reject();  // вже закрито

        Console.WriteLine($"\nФінальний статус: {returnReq.CurrentStatus}");

        // --- Chain of Responsibility ---
        Console.WriteLine("\n--- Ланцюжок Обовʼязків (Chain of Responsibility) ---");

        var salesRep       = new SalesRepHandler();
        var regionalMgr    = new RegionalManagerHandler();
        var director       = new DirectorHandler();

        salesRep.SetNext(regionalMgr).SetNext(director);

        var requests = new[]
        {
            new DiscountRequest("Петренко О.", 10000m, 3),
            new DiscountRequest("Коваль М.",   25000m, 10),
            new DiscountRequest("Бондар І.",   80000m, 25),
            new DiscountRequest("Іванов С.",   15000m, 35),
        };

        foreach (var req in requests)
        {
            Console.WriteLine($"\nЗапит від {req.CustomerName}: {req.RequestedDiscountPercent}% знижки на замовлення {req.OrderAmount:C}");
            salesRep.Handle(req);
        }

        Console.WriteLine("\nГотово!");
    }
}
