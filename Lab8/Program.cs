// Лабораторна робота 8 — Структурні патерни
// Тема: Архітектура сервісів інтернет-магазину
// Патерни (3-й рівень): Facade + Proxy + Bridge

using System;
using System.Collections.Generic;
using System.Threading;

// ======================================================
// ПАТЕРН 1: ФАСАД (Facade)
// Спрощений інтерфейс для оформлення замовлення
// (приховує складну підсистему з кількох сервісів)
// ======================================================

// Підсистема: Сервіс інвентаризації
class InventoryService
{
    private readonly Dictionary<string, int> _stock = new()
    {
        ["Ноутбук Dell"]  = 5,
        ["iPhone 15"]     = 10,
        ["Навушники Sony"] = 20,
        ["Кросівки Nike"] = 0,
    };

    public bool CheckAvailability(string product, int qty)
    {
        bool available = _stock.TryGetValue(product, out int count) && count >= qty;
        Console.WriteLine($"  [Склад] '{product}': {(available ? $"є {count} шт." : "немає в наявності")}");
        return available;
    }

    public void Reserve(string product, int qty)
    {
        _stock[product] -= qty;
        Console.WriteLine($"  [Склад] Зарезервовано {qty} шт. '{product}'");
    }
}

// Підсистема: Платіжний сервіс
class PaymentService
{
    public bool ProcessPayment(string customer, decimal amount, string method)
    {
        Console.WriteLine($"  [Оплата] Клієнт '{customer}', {amount:C} через {method}...");
        Console.WriteLine("  [Оплата] Транзакція успішна ✓");
        return true;
    }

    public void Refund(string customer, decimal amount)
    {
        Console.WriteLine($"  [Оплата] Повернення {amount:C} клієнту '{customer}'");
    }
}

// Підсистема: Сервіс доставки
class ShippingService
{
    public string CreateShipment(string customer, string address, string product)
    {
        string trackingId = $"TRK-{new Random().Next(10000, 99999)}";
        Console.WriteLine($"  [Доставка] Відправляємо '{product}' -> {address}");
        Console.WriteLine($"  [Доставка] Трек-номер: {trackingId}");
        return trackingId;
    }
}

// Підсистема: Сервіс сповіщень
class NotificationService
{
    public void SendEmail(string email, string subject, string body)
    {
        Console.WriteLine($"  [Email] Кому: {email}");
        Console.WriteLine($"  [Email] Тема: {subject}");
    }

    public void SendSms(string phone, string message)
    {
        Console.WriteLine($"  [SMS] На {phone}: {message}");
    }
}

// ФАСАД — один метод замість 5 різних сервісів
class OrderFacade
{
    private readonly InventoryService  _inventory;
    private readonly PaymentService    _payment;
    private readonly ShippingService   _shipping;
    private readonly NotificationService _notifications;

    public OrderFacade()
    {
        _inventory     = new InventoryService();
        _payment       = new PaymentService();
        _shipping      = new ShippingService();
        _notifications = new NotificationService();
    }

    public bool PlaceOrder(string customer, string email, string phone,
                           string product, int qty, decimal price,
                           string address, string paymentMethod)
    {
        Console.WriteLine($"\n  >> Оформлення замовлення: {qty}x '{product}' для {customer}");

        if (!_inventory.CheckAvailability(product, qty))
        {
            Console.WriteLine("  >> ПОМИЛКА: Товар недоступний");
            return false;
        }

        _inventory.Reserve(product, qty);
        decimal total = price * qty;

        if (!_payment.ProcessPayment(customer, total, paymentMethod))
        {
            Console.WriteLine("  >> ПОМИЛКА: Платіж не пройшов");
            return false;
        }

        string trackingId = _shipping.CreateShipment(customer, address, product);

        _notifications.SendEmail(email,
            "Ваше замовлення підтверджено",
            $"Товар: {product}, Трек: {trackingId}");
        _notifications.SendSms(phone, $"Замовлення підтверджено. Трек: {trackingId}");

        Console.WriteLine($"  >> Замовлення успішно оформлено! Трек: {trackingId}");
        return true;
    }
}

// ======================================================
// ПАТЕРН 2: ЗАМІСНИК (Proxy)
// Кешування та контроль доступу до продуктового сервісу
// ======================================================

// Реальний інтерфейс
interface IProductService
{
    string GetProductDetails(string productId);
    decimal GetPrice(string productId);
}

// Реальний сервіс (повільний, дорогий)
class RealProductService : IProductService
{
    public string GetProductDetails(string productId)
    {
        Console.WriteLine($"  [Real API] Запит до БД для '{productId}'...");
        Thread.Sleep(100); // Імітація повільного запиту
        return $"Деталі товару {productId}: висока якість, гарантія 2 роки";
    }

    public decimal GetPrice(string productId)
    {
        Console.WriteLine($"  [Real API] Запит ціни для '{productId}'...");
        Thread.Sleep(50);
        return productId switch
        {
            "PROD-001" => 35000m,
            "PROD-002" => 55000m,
            "PROD-003" => 5500m,
            _          => 0m
        };
    }
}

// Проксі: кешування + логування + контроль доступу
class ProductServiceProxy : IProductService
{
    private readonly RealProductService _real = new();
    private readonly Dictionary<string, string> _detailsCache = new();
    private readonly Dictionary<string, decimal> _priceCache   = new();
    private readonly Dictionary<string, DateTime> _cacheTime   = new();
    private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(5);
    private readonly string _userRole;

    public ProductServiceProxy(string userRole)
    {
        _userRole = userRole;
    }

    public string GetProductDetails(string productId)
    {
        if (_detailsCache.TryGetValue(productId, out string cached) &&
            DateTime.Now - _cacheTime.GetValueOrDefault(productId) < _cacheDuration)
        {
            Console.WriteLine($"  [Proxy-Cache] Деталі '{productId}' з кешу");
            return cached;
        }

        var result = _real.GetProductDetails(productId);
        _detailsCache[productId] = result;
        _cacheTime[productId]    = DateTime.Now;
        return result;
    }

    public decimal GetPrice(string productId)
    {
        // Контроль доступу: адмін бачить ціну до знижки, клієнт — після
        if (_priceCache.TryGetValue(productId, out decimal cachedPrice) &&
            DateTime.Now - _cacheTime.GetValueOrDefault(productId + "_price") < _cacheDuration)
        {
            Console.WriteLine($"  [Proxy-Cache] Ціна '{productId}' з кешу");
            return _userRole == "admin" ? cachedPrice : cachedPrice * 0.95m;
        }

        decimal price = _real.GetPrice(productId);
        _priceCache[productId + "_price"] = price; // ключ з суфіксом для розрізнення
        _cacheTime[productId + "_price"]  = DateTime.Now;

        Console.WriteLine($"  [Proxy-Log] Роль '{_userRole}' запитав ціну {productId}");
        return _userRole == "admin" ? price : price * 0.95m;
    }
}

// ======================================================
// ПАТЕРН 3: МІСТ (Bridge)
// Відокремлення інтерфейсу сповіщення від реалізації каналу
// ======================================================

// Реалізація (Implementation) — канал надсилання
interface INotificationChannel
{
    void Send(string recipient, string content);
    string ChannelName { get; }
}

class EmailChannel : INotificationChannel
{
    public string ChannelName => "Email";
    public void Send(string recipient, string content)
    {
        Console.WriteLine($"  [Email -> {recipient}] {content}");
    }
}

class SmsChannel : INotificationChannel
{
    public string ChannelName => "SMS";
    public void Send(string recipient, string content)
    {
        // SMS обмежені за довжиною
        string truncated = content.Length > 70 ? content[..70] + "..." : content;
        Console.WriteLine($"  [SMS -> {recipient}] {truncated}");
    }
}

class PushChannel : INotificationChannel
{
    public string ChannelName => "Push";
    public void Send(string recipient, string content)
    {
        Console.WriteLine($"  [Push -> {recipient}] 🔔 {content}");
    }
}

// Абстракція (Abstraction) — тип сповіщення
abstract class Notification
{
    protected INotificationChannel _channel;

    protected Notification(INotificationChannel channel)
    {
        _channel = channel;
    }

    public abstract void Notify(string recipient, string data);

    // Міст дозволяє змінювати канал динамічно
    public void SwitchChannel(INotificationChannel channel)
    {
        Console.WriteLine($"  Канал змінено: {_channel.ChannelName} -> {channel.ChannelName}");
        _channel = channel;
    }
}

// Уточнені абстракції
class OrderConfirmationNotification : Notification
{
    public OrderConfirmationNotification(INotificationChannel channel) : base(channel) { }

    public override void Notify(string recipient, string orderId)
    {
        _channel.Send(recipient, $"Замовлення #{orderId} підтверджено! Очікуйте доставку.");
    }
}

class PaymentSuccessNotification : Notification
{
    public PaymentSuccessNotification(INotificationChannel channel) : base(channel) { }

    public override void Notify(string recipient, string amount)
    {
        _channel.Send(recipient, $"Оплата {amount} грн прийнята. Дякуємо за покупку!");
    }
}

class DeliveryStatusNotification : Notification
{
    public DeliveryStatusNotification(INotificationChannel channel) : base(channel) { }

    public override void Notify(string recipient, string status)
    {
        _channel.Send(recipient, $"Статус доставки оновлено: {status}");
    }
}

// ======================================================
// ДЕМОНСТРАЦІЯ
// ======================================================

class Program
{
    static void Main()
    {
        Console.WriteLine("=== ЛР 8: Facade + Proxy + Bridge ===\n");

        // --- Facade ---
        Console.WriteLine("--- Фасад (Facade) ---");
        var orderFacade = new OrderFacade();

        orderFacade.PlaceOrder(
            customer: "Іванов Іван",
            email: "ivan@mail.com",
            phone: "+38050000001",
            product: "Ноутбук Dell",
            qty: 1,
            price: 35000m,
            address: "м. Київ, вул. Хрещатик, 1",
            paymentMethod: "Visa"
        );

        Console.WriteLine();
        orderFacade.PlaceOrder(
            customer: "Петрова Оксана",
            email: "oksana@mail.com",
            phone: "+38050000002",
            product: "Кросівки Nike",  // немає на складі
            qty: 1,
            price: 3200m,
            address: "м. Харків, вул. Сумська, 10",
            paymentMethod: "PayPal"
        );

        // --- Proxy ---
        Console.WriteLine("\n--- Замісник (Proxy) ---");

        IProductService clientService = new ProductServiceProxy("client");
        IProductService adminService  = new ProductServiceProxy("admin");

        Console.WriteLine("Перший запит (клієнт) — йде до реального сервісу:");
        Console.WriteLine(clientService.GetProductDetails("PROD-001"));
        Console.WriteLine($"Ціна для клієнта: {clientService.GetPrice("PROD-001"):C}");

        Console.WriteLine("\nДругий запит (клієнт) — з кешу:");
        Console.WriteLine(clientService.GetProductDetails("PROD-001"));

        Console.WriteLine("\nАдмін запитує ту саму ціну:");
        Console.WriteLine($"Ціна для адміна: {adminService.GetPrice("PROD-001"):C}");

        // --- Bridge ---
        Console.WriteLine("\n--- Міст (Bridge) ---");

        // Одне сповіщення — різні канали
        Notification confirmEmail = new OrderConfirmationNotification(new EmailChannel());
        Notification confirmSms   = new OrderConfirmationNotification(new SmsChannel());
        Notification confirmPush  = new OrderConfirmationNotification(new PushChannel());

        Console.WriteLine("Підтвердження замовлення через різні канали:");
        confirmEmail.Notify("user@mail.com", "ORD-2024-001");
        confirmSms.Notify("+380501234567",   "ORD-2024-001");
        confirmPush.Notify("user_device_id", "ORD-2024-001");

        // Різні сповіщення через один канал
        Console.WriteLine("\nВсі сповіщення через Push:");
        Notification payment  = new PaymentSuccessNotification(new PushChannel());
        Notification delivery = new DeliveryStatusNotification(new PushChannel());

        payment.Notify("user_device_id",  "35000");
        delivery.Notify("user_device_id", "Посилка прибула до відділення");

        // Динамічна зміна каналу
        Console.WriteLine("\nДинамічна зміна каналу:");
        confirmEmail.Notify("user@mail.com", "ORD-2024-002");
        confirmEmail.SwitchChannel(new SmsChannel());
        confirmEmail.Notify("+380501234567", "ORD-2024-002");

        Console.WriteLine("\nГотово!");
    }
}
