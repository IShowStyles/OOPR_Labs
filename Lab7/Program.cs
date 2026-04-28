// Лабораторна робота 7 — Поведінкові патерни
// Тема: Редактор опису товарів з аналізом каталогу
// Патерни: Memento + Visitor (3-й рівень)

using System;
using System.Collections.Generic;

// ======================================================
// ПАТЕРН 1: ЗНІМОК (Memento)
// Undo/Redo для редактора опису товару
// ======================================================

// Знімок (Memento) — зберігає стан
class ProductDescriptionMemento
{
    public string Title { get; }
    public string Description { get; }
    public decimal Price { get; }
    public List<string> Tags { get; }
    public DateTime SavedAt { get; }

    public ProductDescriptionMemento(string title, string description, decimal price, List<string> tags)
    {
        Title       = title;
        Description = description;
        Price       = price;
        Tags        = new List<string>(tags);
        SavedAt     = DateTime.Now;
    }
}

// Originator — об'єкт, чий стан зберігаємо
class ProductEditor
{
    public string Title { get; private set; }
    public string Description { get; private set; }
    public decimal Price { get; private set; }
    private List<string> _tags;

    public IReadOnlyList<string> Tags => _tags;

    public ProductEditor(string title)
    {
        Title       = title;
        Description = "";
        Price       = 0m;
        _tags       = new List<string>();
    }

    public void SetDescription(string desc)
    {
        Console.WriteLine($"  Опис змінено на: '{desc[..Math.Min(desc.Length, 40)]}...'");
        Description = desc;
    }

    public void SetPrice(decimal price)
    {
        Console.WriteLine($"  Ціну змінено з {Price:C} на {price:C}");
        Price = price;
    }

    public void AddTag(string tag)
    {
        _tags.Add(tag);
        Console.WriteLine($"  Тег додано: #{tag}");
    }

    public void SetTitle(string title)
    {
        Console.WriteLine($"  Назву змінено з '{Title}' на '{title}'");
        Title = title;
    }

    // Зберегти знімок
    public ProductDescriptionMemento Save()
    {
        Console.WriteLine("  [Збережено знімок стану]");
        return new ProductDescriptionMemento(Title, Description, Price, _tags);
    }

    // Відновити зі знімку
    public void Restore(ProductDescriptionMemento memento)
    {
        Title       = memento.Title;
        Description = memento.Description;
        Price       = memento.Price;
        _tags       = new List<string>(memento.Tags);
        Console.WriteLine($"  [Відновлено стан від {memento.SavedAt:HH:mm:ss}]");
    }

    public void PrintState()
    {
        Console.WriteLine($"  Назва: {Title}");
        Console.WriteLine($"  Опис:  {(Description.Length > 0 ? Description[..Math.Min(Description.Length, 60)] + "..." : "(порожньо)")}");
        Console.WriteLine($"  Ціна:  {Price:C}");
        Console.WriteLine($"  Теги:  {(Tags.Count > 0 ? "#" + string.Join(" #", Tags) : "(немає)")}");
    }
}

// Caretaker — зберігає стек знімків (undo/redo)
class EditorHistory
{
    private readonly Stack<ProductDescriptionMemento> _undoStack = new();
    private readonly Stack<ProductDescriptionMemento> _redoStack = new();
    private readonly ProductEditor _editor;

    public EditorHistory(ProductEditor editor) => _editor = editor;

    public void Save()
    {
        _undoStack.Push(_editor.Save());
        _redoStack.Clear(); // після нової дії redo недоступний
    }

    public void Undo()
    {
        if (_undoStack.Count == 0)
        {
            Console.WriteLine("  Немає дій для скасування");
            return;
        }
        // Зберегти поточний стан для redo
        _redoStack.Push(_editor.Save());
        // Відновити попередній
        var memento = _undoStack.Pop();
        _editor.Restore(memento);
    }

    public void Redo()
    {
        if (_redoStack.Count == 0)
        {
            Console.WriteLine("  Немає дій для повтору");
            return;
        }
        _undoStack.Push(_editor.Save());
        var memento = _redoStack.Pop();
        _editor.Restore(memento);
    }

    public void PrintHistory()
    {
        Console.WriteLine($"  Undo-стек: {_undoStack.Count} знімків | Redo-стек: {_redoStack.Count} знімків");
    }
}

// ======================================================
// ПАТЕРН 2: ВІДВІДУВАЧ (Visitor)
// Аналіз каталогу товарів різними відвідувачами
// ======================================================

// Елементи каталогу (приймають відвідувача)
interface ICatalogItem
{
    void Accept(ICatalogVisitor visitor);
    string Name { get; }
    decimal Price { get; }
}

class SimpleProduct : ICatalogItem
{
    public string Name { get; }
    public decimal Price { get; }
    public string Category { get; }
    public int StockCount { get; }

    public SimpleProduct(string name, string category, decimal price, int stock)
    {
        Name      = name;
        Category  = category;
        Price     = price;
        StockCount = stock;
    }

    public void Accept(ICatalogVisitor visitor) => visitor.VisitProduct(this);
}

class BundleProduct : ICatalogItem
{
    public string Name { get; }
    public List<SimpleProduct> Items { get; } = new();
    public decimal Discount { get; } // відсоток знижки на набір

    public decimal Price => Items.Sum(i => i.Price) * (1 - Discount / 100);

    public BundleProduct(string name, decimal discountPercent)
    {
        Name     = name;
        Discount = discountPercent;
    }

    public void AddItem(SimpleProduct product) => Items.Add(product);

    public void Accept(ICatalogVisitor visitor) => visitor.VisitBundle(this);
}

// Інтерфейс відвідувача
interface ICatalogVisitor
{
    void VisitProduct(SimpleProduct product);
    void VisitBundle(BundleProduct bundle);
}

// Відвідувач 1: Статистика каталогу
class StatisticsVisitor : ICatalogVisitor
{
    private int _productCount;
    private int _bundleCount;
    private decimal _totalValue;
    private decimal _minPrice = decimal.MaxValue;
    private decimal _maxPrice = decimal.MinValue;
    private string _cheapestName;
    private string _mostExpensiveName;

    public void VisitProduct(SimpleProduct p)
    {
        _productCount++;
        _totalValue += p.Price;
        if (p.Price < _minPrice) { _minPrice = p.Price; _cheapestName = p.Name; }
        if (p.Price > _maxPrice) { _maxPrice = p.Price; _mostExpensiveName = p.Name; }
    }

    public void VisitBundle(BundleProduct b)
    {
        _bundleCount++;
        _totalValue += b.Price;
        if (b.Price < _minPrice) { _minPrice = b.Price; _cheapestName = b.Name; }
        if (b.Price > _maxPrice) { _maxPrice = b.Price; _mostExpensiveName = b.Name; }
    }

    public void PrintReport()
    {
        Console.WriteLine("  Статистика каталогу:");
        Console.WriteLine($"    Окремих товарів:  {_productCount}");
        Console.WriteLine($"    Наборів (bundle): {_bundleCount}");
        Console.WriteLine($"    Загальна вартість: {_totalValue:C}");
        Console.WriteLine($"    Найдешевший: {_cheapestName} ({_minPrice:C})");
        Console.WriteLine($"    Найдорожчий: {_mostExpensiveName} ({_maxPrice:C})");
    }
}

// Відвідувач 2: Генерація XML-експорту
class XmlExportVisitor : ICatalogVisitor
{
    private readonly System.Text.StringBuilder _sb = new();

    public XmlExportVisitor() => _sb.AppendLine("<catalog>");

    public void VisitProduct(SimpleProduct p)
    {
        _sb.AppendLine($"  <product category=\"{p.Category}\">");
        _sb.AppendLine($"    <name>{p.Name}</name>");
        _sb.AppendLine($"    <price>{p.Price}</price>");
        _sb.AppendLine($"    <stock>{p.StockCount}</stock>");
        _sb.AppendLine($"  </product>");
    }

    public void VisitBundle(BundleProduct b)
    {
        _sb.AppendLine($"  <bundle discount=\"{b.Discount}%\">");
        _sb.AppendLine($"    <name>{b.Name}</name>");
        _sb.AppendLine($"    <total_price>{b.Price:F2}</total_price>");
        foreach (var item in b.Items)
            _sb.AppendLine($"    <item>{item.Name}</item>");
        _sb.AppendLine($"  </bundle>");
    }

    public void PrintXml()
    {
        _sb.AppendLine("</catalog>");
        Console.WriteLine(_sb.ToString());
    }
}

// Відвідувач 3: Перевірка знижок
class DiscountAuditVisitor : ICatalogVisitor
{
    public void VisitProduct(SimpleProduct p)
    {
        if (p.StockCount > 50)
            Console.WriteLine($"  [Аудит] '{p.Name}': великий залишок ({p.StockCount} шт.) — рекомендуємо знижку");
        else if (p.StockCount == 0)
            Console.WriteLine($"  [Аудит] '{p.Name}': немає на складі — приховати або оновити");
    }

    public void VisitBundle(BundleProduct b)
    {
        if (b.Discount < 5)
            Console.WriteLine($"  [Аудит] Набір '{b.Name}': знижка лише {b.Discount}% — збільшити для привабливості");
        else
            Console.WriteLine($"  [Аудит] Набір '{b.Name}': знижка {b.Discount}% — добре");
    }
}

// ======================================================
// ДЕМОНСТРАЦІЯ
// ======================================================

class Program
{
    static void Main()
    {
        Console.WriteLine("=== ЛР 7: Memento + Visitor ===\n");

        // --- Memento ---
        Console.WriteLine("--- Знімок (Memento) ---");

        var editor  = new ProductEditor("Ноутбук Dell XPS 15");
        var history = new EditorHistory(editor);

        Console.WriteLine("\nПочатковий стан:");
        editor.PrintState();

        // Перша редакція
        Console.WriteLine("\nРедакція 1:");
        history.Save();
        editor.SetPrice(35000m);
        editor.SetDescription("Потужний ноутбук для роботи та навчання");
        editor.AddTag("ноутбук");
        editor.AddTag("dell");

        // Друга редакція
        Console.WriteLine("\nРедакція 2:");
        history.Save();
        editor.SetTitle("Dell XPS 15 (2024) — SALE");
        editor.SetPrice(31500m);
        editor.SetDescription("АКЦІЯ! Потужний ноутбук зі знижкою 10%!");

        Console.WriteLine("\nПоточний стан:");
        editor.PrintState();
        history.PrintHistory();

        // Undo
        Console.WriteLine("\nСкасовуємо (Undo):");
        history.Undo();
        editor.PrintState();

        // Undo ще раз
        Console.WriteLine("\nСкасовуємо ще раз (Undo):");
        history.Undo();
        editor.PrintState();

        // Redo
        Console.WriteLine("\nПовторюємо (Redo):");
        history.Redo();
        editor.PrintState();
        history.PrintHistory();

        // --- Visitor ---
        Console.WriteLine("\n--- Відвідувач (Visitor) ---");

        var laptop = new SimpleProduct("Ноутбук Dell XPS",   "Електроніка", 35000m, 5);
        var phone  = new SimpleProduct("iPhone 15 Pro",       "Електроніка", 55000m, 0);
        var tshirt = new SimpleProduct("Футболка Nike",       "Одяг",        900m,   80);
        var shoes  = new SimpleProduct("Кросівки Adidas",     "Взуття",      3200m,  15);

        var techBundle = new BundleProduct("Офісний набір", 12);
        techBundle.AddItem(laptop);
        techBundle.AddItem(new SimpleProduct("Мишка Logitech", "Електроніка", 850m, 30));
        techBundle.AddItem(new SimpleProduct("Клавіатура", "Електроніка", 1200m, 25));

        var sportBundle = new BundleProduct("Спортивний набір", 3);
        sportBundle.AddItem(tshirt);
        sportBundle.AddItem(shoes);

        List<ICatalogItem> catalog = new() { laptop, phone, tshirt, shoes, techBundle, sportBundle };

        // Статистика
        Console.WriteLine("Відвідувач статистики:");
        var stats = new StatisticsVisitor();
        foreach (var item in catalog) item.Accept(stats);
        stats.PrintReport();

        // XML
        Console.WriteLine("\nВідвідувач XML-експорту:");
        var xml = new XmlExportVisitor();
        foreach (var item in catalog) item.Accept(xml);
        xml.PrintXml();

        // Аудит знижок
        Console.WriteLine("Відвідувач аудиту знижок:");
        var audit = new DiscountAuditVisitor();
        foreach (var item in catalog) item.Accept(audit);

        Console.WriteLine("\nГотово!");
    }
}
