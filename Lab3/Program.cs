// Лабораторна робота 3 — Поведінкові патерни
// Тема: Система обробки платежів інтернет-магазину
// Патерни: Strategy + Observer + Command (3-й рівень)

using System;
using System.Collections.Generic;

// ======================================================
// ПАТЕРН 1: СТРАТЕГІЯ (Strategy)
// Різні способи оплати
// ======================================================

interface IPaymentStrategy
{
    bool Pay(decimal amount);
    string Name { get; }
}

class CreditCardPayment : IPaymentStrategy
{
    private readonly string _cardNumber;
    public string Name => "Кредитна картка";

    public CreditCardPayment(string cardNumber)
    {
        _cardNumber = cardNumber;
    }

    public bool Pay(decimal amount)
    {
        Console.WriteLine($"[Картка ****{_cardNumber[^4..]}] Списуємо {amount:C}...");
        Console.WriteLine("  Авторизація картки... OK");
        return true;
    }
}

class PayPalPayment : IPaymentStrategy
{
    private readonly string _email;
    public string Name => "PayPal";

    public PayPalPayment(string email)
    {
        _email = email;
    }

    public bool Pay(decimal amount)
    {
        Console.WriteLine($"[PayPal] Оплата через {_email}, сума {amount:C}...");
        Console.WriteLine("  Перенаправлення на PayPal... OK");
        return true;
    }
}

class CryptoPayment : IPaymentStrategy
{
    private readonly string _wallet;
    public string Name => "Криптовалюта";

    public CryptoPayment(string wallet)
    {
        _wallet = wallet;
    }

    public bool Pay(decimal amount)
    {
        Console.WriteLine($"[Crypto] Гаманець {_wallet[..8]}..., сума {amount:C}");
        Console.WriteLine("  Підтвердження транзакції в блокчейні... OK");
        return true;
    }
}

// Контекст стратегії
class PaymentContext
{
    private IPaymentStrategy _strategy;

    public void SetStrategy(IPaymentStrategy strategy)
    {
        _strategy = strategy;
        Console.WriteLine($"Метод оплати змінено на: {strategy.Name}");
    }

    public bool ExecutePayment(decimal amount)
    {
        if (_strategy == null) throw new InvalidOperationException("Не обрано метод оплати");
        return _strategy.Pay(amount);
    }
}

// ======================================================
// ПАТЕРН 2: СПОСТЕРІГАЧ (Observer)
// Сповіщення про зміну статусу замовлення
// ======================================================

// Подія
class OrderStatusChangedEvent
{
    public string OrderId { get; }
    public string OldStatus { get; }
    public string NewStatus { get; }
    public DateTime ChangedAt { get; }

    public OrderStatusChangedEvent(string orderId, string oldStatus, string newStatus)
    {
        OrderId   = orderId;
        OldStatus = oldStatus;
        NewStatus = newStatus;
        ChangedAt = DateTime.Now;
    }
}

// Інтерфейс спостерігача
interface IOrderObserver
{
    void OnStatusChanged(OrderStatusChangedEvent e);
}

// Суб'єкт
class Order
{
    private readonly List<IOrderObserver> _observers = new();
    private string _status = "Новий";

    public string Id { get; }
    public string CustomerEmail { get; }
    public decimal Total { get; }

    public Order(string id, string customerEmail, decimal total)
    {
        Id            = id;
        CustomerEmail = customerEmail;
        Total         = total;
    }

    public void Subscribe(IOrderObserver observer) => _observers.Add(observer);
    public void Unsubscribe(IOrderObserver observer) => _observers.Remove(observer);

    public string Status => _status;

    public void SetStatus(string newStatus)
    {
        var ev = new OrderStatusChangedEvent(Id, _status, newStatus);
        _status = newStatus;
        NotifyAll(ev);
    }

    private void NotifyAll(OrderStatusChangedEvent ev)
    {
        foreach (var obs in _observers)
            obs.OnStatusChanged(ev);
    }
}

// Конкретні спостерігачі
class EmailNotifier : IOrderObserver
{
    public void OnStatusChanged(OrderStatusChangedEvent e)
    {
        Console.WriteLine($"  [Email] Лист клієнту: Замовлення {e.OrderId} -> '{e.NewStatus}'");
    }
}

class SmsNotifier : IOrderObserver
{
    public void OnStatusChanged(OrderStatusChangedEvent e)
    {
        Console.WriteLine($"  [SMS] Повідомлення: Ваше замовлення {e.OrderId} тепер '{e.NewStatus}'");
    }
}

class WarehouseNotifier : IOrderObserver
{
    public void OnStatusChanged(OrderStatusChangedEvent e)
    {
        if (e.NewStatus == "Підтверджено")
            Console.WriteLine($"  [Склад] Починаємо збірку замовлення {e.OrderId}");
        else if (e.NewStatus == "Скасовано")
            Console.WriteLine($"  [Склад] Повертаємо товари замовлення {e.OrderId} на склад");
    }
}

class AnalyticsNotifier : IOrderObserver
{
    private int _totalOrders;

    public void OnStatusChanged(OrderStatusChangedEvent e)
    {
        if (e.NewStatus == "Завершено")
        {
            _totalOrders++;
            Console.WriteLine($"  [Аналітика] Завершено замовлень: {_totalOrders}");
        }
    }
}

// ======================================================
// ПАТЕРН 3: КОМАНДА (Command)
// Дії над кошиком покупок з підтримкою скасування
// ======================================================

interface ICommand
{
    void Execute();
    void Undo();
    string Description { get; }
}

class ShoppingCart
{
    private List<(string item, decimal price)> _items = new();

    public void AddItem(string item, decimal price)
    {
        _items.Add((item, price));
    }

    public bool RemoveItem(string item)
    {
        var found = _items.Find(x => x.item == item);
        if (found.item == null) return false;
        _items.Remove(found);
        return true;
    }

    public void PrintContents()
    {
        if (_items.Count == 0)
        {
            Console.WriteLine("  Кошик порожній");
            return;
        }
        decimal total = 0;
        foreach (var (item, price) in _items)
        {
            Console.WriteLine($"  - {item}: {price:C}");
            total += price;
        }
        Console.WriteLine($"  Разом: {total:C}");
    }
}

class AddToCartCommand : ICommand
{
    private readonly ShoppingCart _cart;
    private readonly string _item;
    private readonly decimal _price;

    public string Description => $"Додати '{_item}' до кошика";

    public AddToCartCommand(ShoppingCart cart, string item, decimal price)
    {
        _cart  = cart;
        _item  = item;
        _price = price;
    }

    public void Execute()
    {
        _cart.AddItem(_item, _price);
        Console.WriteLine($"  + '{_item}' додано до кошика");
    }

    public void Undo()
    {
        _cart.RemoveItem(_item);
        Console.WriteLine($"  - '{_item}' видалено з кошика (скасування)");
    }
}

class RemoveFromCartCommand : ICommand
{
    private readonly ShoppingCart _cart;
    private readonly string _item;
    private readonly decimal _price;
    private bool _wasRemoved;

    public string Description => $"Видалити '{_item}' з кошика";

    public RemoveFromCartCommand(ShoppingCart cart, string item, decimal price)
    {
        _cart  = cart;
        _item  = item;
        _price = price;
    }

    public void Execute()
    {
        _wasRemoved = _cart.RemoveItem(_item);
        if (_wasRemoved)
            Console.WriteLine($"  - '{_item}' видалено з кошика");
        else
            Console.WriteLine($"  '{_item}' не знайдено в кошику");
    }

    public void Undo()
    {
        if (_wasRemoved)
        {
            _cart.AddItem(_item, _price);
            Console.WriteLine($"  + '{_item}' повернуто до кошика (скасування)");
        }
    }
}

// Invoker — зберігає та виконує команди
class CartInvoker
{
    private readonly Stack<ICommand> _history = new();

    public void ExecuteCommand(ICommand command)
    {
        command.Execute();
        _history.Push(command);
    }

    public void UndoLast()
    {
        if (_history.Count == 0)
        {
            Console.WriteLine("  Немає дій для скасування");
            return;
        }
        var command = _history.Pop();
        Console.WriteLine($"  Скасовуємо: {command.Description}");
        command.Undo();
    }

    public void PrintHistory()
    {
        Console.WriteLine($"  Історія дій ({_history.Count} команд):");
        foreach (var cmd in _history)
            Console.WriteLine($"    • {cmd.Description}");
    }
}

// ======================================================
// ДЕМОНСТРАЦІЯ
// ======================================================

class Program
{
    static void Main()
    {
        Console.WriteLine("=== ЛР 3: Strategy + Observer + Command ===\n");

        // --- Strategy ---
        Console.WriteLine("--- Стратегія (Strategy) ---");
        var payment = new PaymentContext();

        payment.SetStrategy(new CreditCardPayment("4111111111111234"));
        payment.ExecutePayment(1500m);

        Console.WriteLine();
        payment.SetStrategy(new PayPalPayment("user@example.com"));
        payment.ExecutePayment(750m);

        Console.WriteLine();
        payment.SetStrategy(new CryptoPayment("0xABCDEF1234567890ABCDEF"));
        payment.ExecutePayment(3200m);

        // --- Observer ---
        Console.WriteLine("\n--- Спостерігач (Observer) ---");
        var order = new Order("ORD-2024-001", "client@shop.ua", 2500m);

        var email     = new EmailNotifier();
        var sms       = new SmsNotifier();
        var warehouse = new WarehouseNotifier();
        var analytics = new AnalyticsNotifier();

        order.Subscribe(email);
        order.Subscribe(sms);
        order.Subscribe(warehouse);
        order.Subscribe(analytics);

        Console.WriteLine("Статус: Новий -> Підтверджено");
        order.SetStatus("Підтверджено");

        Console.WriteLine("\nСтатус: Підтверджено -> В дорозі");
        order.SetStatus("В дорозі");

        Console.WriteLine("\nСтатус: В дорозі -> Завершено");
        order.SetStatus("Завершено");

        // --- Command ---
        Console.WriteLine("\n--- Команда (Command) ---");
        var cart    = new ShoppingCart();
        var invoker = new CartInvoker();

        Console.WriteLine("Додаємо товари:");
        invoker.ExecuteCommand(new AddToCartCommand(cart, "iPhone 15", 42000m));
        invoker.ExecuteCommand(new AddToCartCommand(cart, "Чохол для iPhone", 500m));
        invoker.ExecuteCommand(new AddToCartCommand(cart, "Захисне скло", 250m));

        Console.WriteLine("\nВміст кошика:");
        cart.PrintContents();

        Console.WriteLine("\nВидаляємо захисне скло:");
        invoker.ExecuteCommand(new RemoveFromCartCommand(cart, "Захисне скло", 250m));

        Console.WriteLine("\nСкасовуємо останню дію:");
        invoker.UndoLast();

        Console.WriteLine("\nВміст кошика після скасування:");
        cart.PrintContents();

        Console.WriteLine("\nІсторія команд:");
        invoker.PrintHistory();

        Console.WriteLine("\nГотово!");
    }
}
