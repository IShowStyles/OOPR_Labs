// Лабораторна робота 6 — Поведінкові патерни
// Тема: Система пошуку та чат підтримки магазину
// Патерни: Interpreter + Mediator (3-й рівень)

using System;
using System.Collections.Generic;
using System.Linq;

// ======================================================
// ПАТЕРН 1: ІНТЕРПРЕТАТОР (Interpreter)
// Мова пошукових запитів для каталогу товарів
// ======================================================

class SearchContext
{
    public List<Product> Products { get; }

    public SearchContext(List<Product> products)
    {
        Products = products;
    }
}

class Product
{
    public string Name { get; }
    public string Category { get; }
    public decimal Price { get; }
    public bool InStock { get; }

    public Product(string name, string category, decimal price, bool inStock = true)
    {
        Name     = name;
        Category = category;
        Price    = price;
        InStock  = inStock;
    }

    public override string ToString() =>
        $"{Name} | {Category} | {Price:C} | {(InStock ? "В наявності" : "Немає")}";
}

// Абстрактний вираз
interface IExpression
{
    IEnumerable<Product> Interpret(SearchContext context);
    string Describe();
}

// Термінальний вираз: пошук за категорією
class CategoryExpression : IExpression
{
    private readonly string _category;

    public CategoryExpression(string category) => _category = category;

    public IEnumerable<Product> Interpret(SearchContext ctx) =>
        ctx.Products.Where(p =>
            p.Category.Contains(_category, StringComparison.OrdinalIgnoreCase));

    public string Describe() => $"Категорія містить '{_category}'";
}

// Термінальний вираз: ціна не більше
class MaxPriceExpression : IExpression
{
    private readonly decimal _maxPrice;

    public MaxPriceExpression(decimal maxPrice) => _maxPrice = maxPrice;

    public IEnumerable<Product> Interpret(SearchContext ctx) =>
        ctx.Products.Where(p => p.Price <= _maxPrice);

    public string Describe() => $"Ціна ≤ {_maxPrice:C}";
}

// Термінальний вираз: тільки в наявності
class InStockExpression : IExpression
{
    public IEnumerable<Product> Interpret(SearchContext ctx) =>
        ctx.Products.Where(p => p.InStock);

    public string Describe() => "Тільки в наявності";
}

// Термінальний вираз: пошук за назвою
class NameExpression : IExpression
{
    private readonly string _keyword;

    public NameExpression(string keyword) => _keyword = keyword;

    public IEnumerable<Product> Interpret(SearchContext ctx) =>
        ctx.Products.Where(p =>
            p.Name.Contains(_keyword, StringComparison.OrdinalIgnoreCase));

    public string Describe() => $"Назва містить '{_keyword}'";
}

// Нетермінальний вираз: AND (перетин)
class AndExpression : IExpression
{
    private readonly IExpression _left;
    private readonly IExpression _right;

    public AndExpression(IExpression left, IExpression right)
    {
        _left  = left;
        _right = right;
    }

    public IEnumerable<Product> Interpret(SearchContext ctx)
    {
        var leftResult  = _left.Interpret(ctx).ToHashSet();
        var rightResult = _right.Interpret(ctx).ToHashSet();
        return leftResult.Intersect(rightResult);
    }

    public string Describe() => $"({_left.Describe()}) І ({_right.Describe()})";
}

// Нетермінальний вираз: OR (обʼєднання)
class OrExpression : IExpression
{
    private readonly IExpression _left;
    private readonly IExpression _right;

    public OrExpression(IExpression left, IExpression right)
    {
        _left  = left;
        _right = right;
    }

    public IEnumerable<Product> Interpret(SearchContext ctx)
    {
        return _left.Interpret(ctx).Union(_right.Interpret(ctx));
    }

    public string Describe() => $"({_left.Describe()}) АБО ({_right.Describe()})";
}

// ======================================================
// ПАТЕРН 2: ПОСЕРЕДНИК (Mediator)
// Чат-система підтримки між клієнтом, ботом і оператором
// ======================================================

// Інтерфейс медіатора
interface IChatMediator
{
    void Register(ChatParticipant participant);
    void SendMessage(string from, string message, string? toRole = null);
}

// Конкретний медіатор — диспетчер чату підтримки
class SupportChatMediator : IChatMediator
{
    private readonly Dictionary<string, ChatParticipant> _participants = new();

    public void Register(ChatParticipant participant)
    {
        _participants[participant.Name] = participant;
        participant.Mediator = this;
        Console.WriteLine($"  [Чат] '{participant.Name}' приєднався до чату");
    }

    public void SendMessage(string from, string message, string? toRole = null)
    {
        if (toRole != null)
        {
            // Надіслати конкретному учаснику
            if (_participants.TryGetValue(toRole, out var target))
                target.Receive(from, message);
            else
                Console.WriteLine($"  [Чат] Учасник '{toRole}' не знайдений");
        }
        else
        {
            // Broadcast всім крім відправника
            foreach (var (name, participant) in _participants)
                if (name != from)
                    participant.Receive(from, message);
        }
    }
}

// Базовий учасник
abstract class ChatParticipant
{
    public string Name { get; }
    public IChatMediator Mediator { get; set; }

    protected ChatParticipant(string name) => Name = name;

    public abstract void Receive(string from, string message);
    public void Send(string message, string? to = null) =>
        Mediator.SendMessage(Name, message, to);
}

// Клієнт
class CustomerParticipant : ChatParticipant
{
    public CustomerParticipant(string name) : base(name) { }

    public override void Receive(string from, string message)
    {
        Console.WriteLine($"  [{Name}] Отримав від '{from}': {message}");
    }
}

// Бот підтримки
class BotParticipant : ChatParticipant
{
    private readonly Dictionary<string, string> _autoReplies = new()
    {
        ["статус замовлення"] = "Перевірте статус у особистому кабінеті або надайте номер замовлення.",
        ["повернення"]        = "Для повернення товару оформіть заявку в розділі 'Мої замовлення'.",
        ["доставка"]          = "Стандартна доставка: 2-5 днів. Екпрес: наступного дня.",
        ["оплата"]            = "Приймаємо: картки Visa/MasterCard, PayPal, накладений платіж.",
    };

    public BotParticipant() : base("Бот-підтримки") { }

    public override void Receive(string from, string message)
    {
        Console.WriteLine($"  [Бот] Отримав від '{from}': {message}");
        string lower = message.ToLower();
        foreach (var (keyword, reply) in _autoReplies)
        {
            if (lower.Contains(keyword))
            {
                Console.WriteLine($"  [Бот] Автовідповідь для '{from}': {reply}");
                Mediator.SendMessage(Name, reply, from);
                return;
            }
        }
        Console.WriteLine($"  [Бот] Не знайшов відповіді, передаю оператору...");
        Mediator.SendMessage(Name, $"Запит від клієнта '{from}': {message}", "Оператор Оля");
    }
}

// Оператор
class OperatorParticipant : ChatParticipant
{
    public OperatorParticipant(string name) : base(name) { }

    public override void Receive(string from, string message)
    {
        Console.WriteLine($"  [{Name}] Отримав від '{from}': {message}");
        Console.WriteLine($"  [{Name}] Опрацьовую запит...");
    }
}

// ======================================================
// ДЕМОНСТРАЦІЯ
// ======================================================

class Program
{
    static void Main()
    {
        Console.WriteLine("=== ЛР 6: Interpreter + Mediator ===\n");

        // --- Interpreter ---
        Console.WriteLine("--- Інтерпретатор (Interpreter) ---");

        var products = new List<Product>
        {
            new("Ноутбук Dell XPS",     "Електроніка",  35000m, true),
            new("iPhone 15 Pro",         "Електроніка",  55000m, true),
            new("Навушники Sony WH",     "Електроніка",  5500m,  true),
            new("Навушники Beats",       "Електроніка",  8000m,  false),
            new("Футболка Nike",         "Одяг",         900m,   true),
            new("Куртка Adidas зимова",  "Одяг",         4500m,  true),
            new("Кросівки Nike Air",     "Взуття",       5200m,  false),
            new("Кросівки Puma",         "Взуття",       2800m,  true),
        };

        var context = new SearchContext(products);

        // Запит 1: Електроніка до 10000 грн в наявності
        IExpression query1 = new AndExpression(
            new AndExpression(
                new CategoryExpression("Електроніка"),
                new MaxPriceExpression(10000m)
            ),
            new InStockExpression()
        );
        Console.WriteLine($"\nЗапит: {query1.Describe()}");
        foreach (var p in query1.Interpret(context))
            Console.WriteLine($"  -> {p}");

        // Запит 2: Взуття АБО Одяг до 5000 грн
        IExpression query2 = new AndExpression(
            new OrExpression(
                new CategoryExpression("Взуття"),
                new CategoryExpression("Одяг")
            ),
            new MaxPriceExpression(5000m)
        );
        Console.WriteLine($"\nЗапит: {query2.Describe()}");
        foreach (var p in query2.Interpret(context))
            Console.WriteLine($"  -> {p}");

        // Запит 3: Назва містить "Nike" в наявності
        IExpression query3 = new AndExpression(
            new NameExpression("Nike"),
            new InStockExpression()
        );
        Console.WriteLine($"\nЗапит: {query3.Describe()}");
        foreach (var p in query3.Interpret(context))
            Console.WriteLine($"  -> {p}");

        // --- Mediator ---
        Console.WriteLine("\n--- Посередник (Mediator) ---");

        var mediator = new SupportChatMediator();
        var client1  = new CustomerParticipant("Клієнт Іван");
        var bot      = new BotParticipant();
        var operator1 = new OperatorParticipant("Оператор Оля");

        mediator.Register(client1);
        mediator.Register(bot);
        mediator.Register(operator1);

        Console.WriteLine();
        Console.WriteLine("  Клієнт запитує про доставку:");
        client1.Send("Скажіть, яка у вас доставка?", "Бот-підтримки");

        Console.WriteLine();
        Console.WriteLine("  Клієнт запитує про незнайому тему:");
        client1.Send("Чи є у вас знижки на день народження?", "Бот-підтримки");

        Console.WriteLine();
        Console.WriteLine("  Оператор відповідає клієнту:");
        operator1.Send("Так! При замовленні від 1000 грн у день народження — 20% знижка!", "Клієнт Іван");

        Console.WriteLine();
        Console.WriteLine("  Broadcast від оператора:");
        operator1.Send("Нагадую: завтра акція -30% на всю електроніку!");

        Console.WriteLine("\nГотово!");
    }
}
