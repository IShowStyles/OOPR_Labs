// Лабораторна робота 2 — Породжуючі патерни
// Тема: Конфігуратор комп'ютерів в інтернет-магазині
// Патерни: Prototype + Builder (3-й рівень)

using System;
using System.Collections.Generic;
using System.Text;

// ======================================================
// ПАТЕРН 1: ПРОТОТИП (Prototype)
// Клонування готових конфігурацій ПК
// ======================================================

interface IPrototype<T>
{
    T Clone();
}

class ComputerConfig : IPrototype<ComputerConfig>
{
    public string CPU { get; set; }
    public string GPU { get; set; }
    public int RAM { get; set; }          // GB
    public int Storage { get; set; }      // GB
    public string OS { get; set; }
    public List<string> Extras { get; set; }

    public ComputerConfig()
    {
        Extras = new List<string>();
    }

    // Глибоке копіювання (Deep Clone)
    public ComputerConfig Clone()
    {
        return new ComputerConfig
        {
            CPU     = this.CPU,
            GPU     = this.GPU,
            RAM     = this.RAM,
            Storage = this.Storage,
            OS      = this.OS,
            Extras  = new List<string>(this.Extras)
        };
    }

    public override string ToString()
    {
        string extras = Extras.Count > 0 ? string.Join(", ", Extras) : "немає";
        return $"CPU: {CPU} | GPU: {GPU} | RAM: {RAM}GB | SSD: {Storage}GB | OS: {OS} | Додатки: {extras}";
    }
}

// Реєстр прототипів
class ConfigRegistry
{
    private Dictionary<string, ComputerConfig> _configs = new();

    public void Register(string name, ComputerConfig config)
    {
        _configs[name] = config;
    }

    public ComputerConfig GetClone(string name)
    {
        if (!_configs.ContainsKey(name))
            throw new KeyNotFoundException($"Конфігурацію '{name}' не знайдено");
        return _configs[name].Clone();
    }
}

// ======================================================
// ПАТЕРН 2: БУДІВЕЛЬНИК (Builder)
// Покрокова збірка складного замовлення
// ======================================================

class Order
{
    public string Customer { get; set; }
    public List<string> Items { get; set; } = new();
    public string DeliveryAddress { get; set; }
    public string PaymentMethod { get; set; }
    public bool GiftWrap { get; set; }
    public string PromoCode { get; set; }
    public decimal TotalPrice { get; set; }

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"  Покупець:    {Customer}");
        sb.AppendLine($"  Товари:      {string.Join(", ", Items)}");
        sb.AppendLine($"  Адреса:      {DeliveryAddress}");
        sb.AppendLine($"  Оплата:      {PaymentMethod}");
        sb.AppendLine($"  Подарунок:   {(GiftWrap ? "Так" : "Ні")}");
        sb.AppendLine($"  Промокод:    {(string.IsNullOrEmpty(PromoCode) ? "відсутній" : PromoCode)}");
        sb.Append(    $"  Сума:        {TotalPrice:C}");
        return sb.ToString();
    }
}

// Інтерфейс будівельника
interface IOrderBuilder
{
    IOrderBuilder SetCustomer(string name);
    IOrderBuilder AddItem(string item, decimal price);
    IOrderBuilder SetDeliveryAddress(string address);
    IOrderBuilder SetPaymentMethod(string method);
    IOrderBuilder SetGiftWrap(bool wrap);
    IOrderBuilder ApplyPromoCode(string code, decimal discountPercent);
    Order Build();
}

// Конкретний будівельник
class OrderBuilder : IOrderBuilder
{
    private Order _order = new Order();

    public IOrderBuilder SetCustomer(string name)
    {
        _order.Customer = name;
        return this;
    }

    public IOrderBuilder AddItem(string item, decimal price)
    {
        _order.Items.Add(item);
        _order.TotalPrice += price;
        return this;
    }

    public IOrderBuilder SetDeliveryAddress(string address)
    {
        _order.DeliveryAddress = address;
        return this;
    }

    public IOrderBuilder SetPaymentMethod(string method)
    {
        _order.PaymentMethod = method;
        return this;
    }

    public IOrderBuilder SetGiftWrap(bool wrap)
    {
        _order.GiftWrap = wrap;
        if (wrap) _order.TotalPrice += 50m;
        return this;
    }

    public IOrderBuilder ApplyPromoCode(string code, decimal discountPercent)
    {
        _order.PromoCode = code;
        _order.TotalPrice *= (1 - discountPercent / 100);
        return this;
    }

    public Order Build()
    {
        var result = _order;
        _order = new Order(); // скидаємо для наступного використання
        return result;
    }
}

// Директор — знає готові рецепти збірки
class OrderDirector
{
    private readonly IOrderBuilder _builder;

    public OrderDirector(IOrderBuilder builder)
    {
        _builder = builder;
    }

    public Order BuildGiftOrder(string customer, string address)
    {
        return _builder
            .SetCustomer(customer)
            .AddItem("Навушники Sony", 2500m)
            .AddItem("Чохол", 300m)
            .SetDeliveryAddress(address)
            .SetPaymentMethod("Карта Visa")
            .SetGiftWrap(true)
            .ApplyPromoCode("GIFT10", 10)
            .Build();
    }

    public Order BuildSimpleOrder(string customer, string item, decimal price, string address)
    {
        return _builder
            .SetCustomer(customer)
            .AddItem(item, price)
            .SetDeliveryAddress(address)
            .SetPaymentMethod("Накладений платіж")
            .SetGiftWrap(false)
            .Build();
    }
}

// ======================================================
// ДЕМОНСТРАЦІЯ
// ======================================================

class Program
{
    static void Main()
    {
        Console.WriteLine("=== ЛР 2: Prototype + Builder ===\n");

        // --- Prototype ---
        Console.WriteLine("--- Прототип (Prototype) ---");

        var registry = new ConfigRegistry();

        // Реєструємо базові конфігурації
        var gaming = new ComputerConfig
        {
            CPU = "Intel i7-13700K", GPU = "RTX 4070", RAM = 32, Storage = 1000, OS = "Windows 11"
        };
        gaming.Extras.Add("RGB-підсвітка");
        registry.Register("gaming", gaming);

        var office = new ComputerConfig
        {
            CPU = "Intel i5-13400", GPU = "Intel UHD", RAM = 16, Storage = 512, OS = "Windows 11"
        };
        registry.Register("office", office);

        // Клієнт клонує і модифікує
        Console.WriteLine("Базова ігрова конфігурація:");
        Console.WriteLine("  " + gaming);

        var customGaming = registry.GetClone("gaming");
        customGaming.RAM = 64;
        customGaming.Extras.Add("Водяне охолодження");
        Console.WriteLine("\nКастомна ігрова (клон + зміни):");
        Console.WriteLine("  " + customGaming);

        Console.WriteLine("\nОригінал не змінився:");
        Console.WriteLine("  " + gaming);

        var officeClone = registry.GetClone("office");
        officeClone.OS = "Ubuntu 22.04";
        Console.WriteLine("\nОфісна для Linux (клон):");
        Console.WriteLine("  " + officeClone);

        // --- Builder ---
        Console.WriteLine("\n--- Будівельник (Builder) ---");

        var builder  = new OrderBuilder();
        var director = new OrderDirector(builder);

        Console.WriteLine("Замовлення 1 (подарунок):");
        var order1 = director.BuildGiftOrder("Іванов Іван", "м. Київ, вул. Хрещатик, 1");
        Console.WriteLine(order1);

        Console.WriteLine("\nЗамовлення 2 (просте):");
        var order2 = director.BuildSimpleOrder("Петрова Оксана", "Монітор LG 27\"", 8500m, "м. Харків, вул. Сумська, 10");
        Console.WriteLine(order2);

        // Ручна збірка через builder
        Console.WriteLine("\nЗамовлення 3 (ручна збірка):");
        var order3 = builder
            .SetCustomer("Коваль Микола")
            .AddItem("Клавіатура механічна", 1200m)
            .AddItem("Мишка бездротова", 800m)
            .AddItem("Килимок для миші", 350m)
            .SetDeliveryAddress("м. Львів, пл. Ринок, 5")
            .SetPaymentMethod("Google Pay")
            .ApplyPromoCode("SUMMER15", 15)
            .Build();
        Console.WriteLine(order3);

        Console.WriteLine("\nГотово!");
    }
}
