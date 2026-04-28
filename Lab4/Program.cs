// Лабораторна робота 4 — Макрокоманди + Template Method
// Тема: Система звітності та пакетної обробки замовлень
// Патерни: Macrocommands + Template Method (3-й рівень)

using System;
using System.Collections.Generic;

// ======================================================
// ПАТЕРН 1: МАКРОКОМАНДИ (Macro Command)
// Пакетне виконання операцій над замовленнями
// ======================================================

// Базова команда
interface ICommand
{
    void Execute();
    void Undo();
    string Name { get; }
}

// Конкретні команди

class ValidateOrderCommand : ICommand
{
    private readonly string _orderId;
    public string Name => $"Валідація замовлення {_orderId}";

    public ValidateOrderCommand(string orderId) => _orderId = orderId;

    public void Execute() =>
        Console.WriteLine($"  [Валідація] Замовлення {_orderId}: перевірка даних... OK");

    public void Undo() =>
        Console.WriteLine($"  [Валідація] Скасовано перевірку замовлення {_orderId}");
}

class ReserveStockCommand : ICommand
{
    private readonly string _orderId;
    private readonly string _product;
    public string Name => $"Резервування товару '{_product}'";

    public ReserveStockCommand(string orderId, string product)
    {
        _orderId = orderId;
        _product = product;
    }

    public void Execute() =>
        Console.WriteLine($"  [Склад] Зарезервовано '{_product}' для замовлення {_orderId}");

    public void Undo() =>
        Console.WriteLine($"  [Склад] Звільнено резерв '{_product}' замовлення {_orderId}");
}

class ChargePaymentCommand : ICommand
{
    private readonly string _orderId;
    private readonly decimal _amount;
    public string Name => $"Списання {_amount:C} для {_orderId}";

    public ChargePaymentCommand(string orderId, decimal amount)
    {
        _orderId = orderId;
        _amount  = amount;
    }

    public void Execute() =>
        Console.WriteLine($"  [Оплата] Списано {_amount:C} з рахунку замовлення {_orderId}");

    public void Undo() =>
        Console.WriteLine($"  [Оплата] Повернуто {_amount:C} на рахунок замовлення {_orderId}");
}

class SendConfirmationCommand : ICommand
{
    private readonly string _orderId;
    private readonly string _email;
    public string Name => $"Email-підтвердження для {_orderId}";

    public SendConfirmationCommand(string orderId, string email)
    {
        _orderId = orderId;
        _email   = email;
    }

    public void Execute() =>
        Console.WriteLine($"  [Email] Підтвердження надіслано на {_email}");

    public void Undo() =>
        Console.WriteLine($"  [Email] Не можна скасувати відправлений лист");
}

// Макрокоманда — виконує список команд як одну
class MacroCommand : ICommand
{
    private readonly List<ICommand> _commands = new();
    private readonly Stack<ICommand> _executed = new();

    public string Name { get; }

    public MacroCommand(string name) => Name = name;

    public void Add(ICommand command) => _commands.Add(command);

    public void Execute()
    {
        Console.WriteLine($"  >> Виконання макрокоманди: '{Name}'");
        foreach (var cmd in _commands)
        {
            cmd.Execute();
            _executed.Push(cmd);
        }
        Console.WriteLine($"  >> '{Name}' виконано успішно");
    }

    public void Undo()
    {
        Console.WriteLine($"  >> Скасування макрокоманди: '{Name}'");
        while (_executed.Count > 0)
        {
            var cmd = _executed.Pop();
            cmd.Undo();
        }
        Console.WriteLine($"  >> '{Name}' скасовано");
    }
}

// Invoker з підтримкою пакетного виконання
class OrderProcessor
{
    private readonly Queue<ICommand> _queue = new();
    private readonly Stack<ICommand> _history = new();

    public void Enqueue(ICommand command) => _queue.Enqueue(command);

    public void ProcessAll()
    {
        Console.WriteLine($"\nОбробка {_queue.Count} команд(и) у черзі...");
        while (_queue.Count > 0)
        {
            var cmd = _queue.Dequeue();
            cmd.Execute();
            _history.Push(cmd);
        }
    }

    public void UndoLast()
    {
        if (_history.Count == 0)
        {
            Console.WriteLine("Немає команд для скасування");
            return;
        }
        _history.Pop().Undo();
    }
}

// ======================================================
// ПАТЕРН 2: ШАБЛОННИЙ МЕТОД (Template Method)
// Генерація різних видів звітів
// ======================================================

abstract class ReportGenerator
{
    // Шаблонний метод — визначає скелет алгоритму
    public void Generate(string title)
    {
        Console.WriteLine($"\n{'=', -40}");
        OpenDocument();
        WriteHeader(title);
        WriteBody();
        WriteFooter();
        CloseDocument();
        Console.WriteLine($"{'=', -40}");
    }

    protected abstract void OpenDocument();
    protected abstract void WriteHeader(string title);
    protected abstract void WriteBody();
    protected abstract void WriteFooter();

    protected virtual void CloseDocument()
    {
        Console.WriteLine("  [Документ закрито]");
    }
}

// Конкретний шаблон: HTML-звіт
class HtmlReportGenerator : ReportGenerator
{
    private readonly List<(string product, int qty, decimal price)> _sales;

    public HtmlReportGenerator(List<(string, int, decimal)> sales) => _sales = sales;

    protected override void OpenDocument() =>
        Console.WriteLine("  <html><body>");

    protected override void WriteHeader(string title) =>
        Console.WriteLine($"  <h1>{title}</h1>");

    protected override void WriteBody()
    {
        Console.WriteLine("  <table border='1'>");
        Console.WriteLine("  <tr><th>Товар</th><th>Кількість</th><th>Сума</th></tr>");
        foreach (var (product, qty, price) in _sales)
            Console.WriteLine($"  <tr><td>{product}</td><td>{qty}</td><td>{qty * price:C}</td></tr>");
        Console.WriteLine("  </table>");
    }

    protected override void WriteFooter()
    {
        decimal total = 0;
        foreach (var (_, qty, price) in _sales) total += qty * price;
        Console.WriteLine($"  <footer>Загальна сума: {total:C}</footer>");
    }

    protected override void CloseDocument() =>
        Console.WriteLine("  </body></html>");
}

// Конкретний шаблон: CSV-звіт
class CsvReportGenerator : ReportGenerator
{
    private readonly List<(string product, int qty, decimal price)> _sales;

    public CsvReportGenerator(List<(string, int, decimal)> sales) => _sales = sales;

    protected override void OpenDocument() =>
        Console.WriteLine("  # CSV файл відкрито");

    protected override void WriteHeader(string title) =>
        Console.WriteLine($"  # Звіт: {title}");

    protected override void WriteBody()
    {
        Console.WriteLine("  Товар,Кількість,Ціна,Сума");
        foreach (var (product, qty, price) in _sales)
            Console.WriteLine($"  {product},{qty},{price},{qty * price}");
    }

    protected override void WriteFooter()
    {
        decimal total = 0;
        foreach (var (_, qty, price) in _sales) total += qty * price;
        Console.WriteLine($"  # Підсумок: {total}");
    }
}

// Конкретний шаблон: Консольний звіт
class ConsoleReportGenerator : ReportGenerator
{
    private readonly List<(string product, int qty, decimal price)> _sales;

    public ConsoleReportGenerator(List<(string, int, decimal)> sales) => _sales = sales;

    protected override void OpenDocument() => Console.WriteLine();

    protected override void WriteHeader(string title)
    {
        Console.WriteLine($"  {title.ToUpper()}");
        Console.WriteLine($"  {new string('-', 40)}");
    }

    protected override void WriteBody()
    {
        Console.WriteLine($"  {"Товар",-20} {"К-ть",5} {"Сума",12}");
        foreach (var (product, qty, price) in _sales)
            Console.WriteLine($"  {product,-20} {qty,5} {qty * price,12:C}");
    }

    protected override void WriteFooter()
    {
        decimal total = 0;
        foreach (var (_, qty, price) in _sales) total += qty * price;
        Console.WriteLine($"  {new string('-', 40)}");
        Console.WriteLine($"  {"РАЗОМ:",-20} {"",5} {total,12:C}");
    }
}

// ======================================================
// ДЕМОНСТРАЦІЯ
// ======================================================

class Program
{
    static void Main()
    {
        Console.WriteLine("=== ЛР 4: Макрокоманди + Template Method ===\n");

        // --- Macrocommands ---
        Console.WriteLine("--- Макрокоманди ---");

        // Збираємо макрокоманду «Оформити замовлення»
        var placeOrder = new MacroCommand("Оформити замовлення ORD-001");
        placeOrder.Add(new ValidateOrderCommand("ORD-001"));
        placeOrder.Add(new ReserveStockCommand("ORD-001", "Ноутбук Dell XPS"));
        placeOrder.Add(new ChargePaymentCommand("ORD-001", 35000m));
        placeOrder.Add(new SendConfirmationCommand("ORD-001", "buyer@mail.com"));

        var processor = new OrderProcessor();
        processor.Enqueue(placeOrder);

        // Додаємо ще одне замовлення
        var placeOrder2 = new MacroCommand("Оформити замовлення ORD-002");
        placeOrder2.Add(new ValidateOrderCommand("ORD-002"));
        placeOrder2.Add(new ReserveStockCommand("ORD-002", "Навушники Apple AirPods"));
        placeOrder2.Add(new ChargePaymentCommand("ORD-002", 5500m));
        placeOrder2.Add(new SendConfirmationCommand("ORD-002", "user2@mail.com"));

        processor.Enqueue(placeOrder2);
        processor.ProcessAll();

        Console.WriteLine("\nСкасовуємо останнє замовлення:");
        processor.UndoLast();

        // --- Template Method ---
        Console.WriteLine("\n--- Шаблонний Метод (Template Method) ---");

        var sales = new List<(string, int, decimal)>
        {
            ("Ноутбук Dell", 3, 35000m),
            ("Миша Logitech", 10, 850m),
            ("Клавіатура", 7, 1200m)
        };

        Console.WriteLine("Звіт у форматі Консоль:");
        ReportGenerator report = new ConsoleReportGenerator(sales);
        report.Generate("Звіт про продажі — Квітень 2024");

        Console.WriteLine("\nЗвіт у форматі HTML:");
        report = new HtmlReportGenerator(sales);
        report.Generate("Звіт про продажі — Квітень 2024");

        Console.WriteLine("\nЗвіт у форматі CSV:");
        report = new CsvReportGenerator(sales);
        report.Generate("Звіт про продажі — Квітень 2024");

        Console.WriteLine("\nГотово!");
    }
}
