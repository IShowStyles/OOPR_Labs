// Лабораторна робота 1 — Породжуючі патерни
// Тема: Система доставки товарів
// Патерни: Factory Method + Abstract Factory (3-й рівень)

using System;

// ======================================================
// ПАТЕРН 1: ФАБРИЧНИЙ МЕТОД (Factory Method)
// Створення різних видів транспорту для доставки
// ======================================================

// Абстрактний продукт
interface IDelivery
{
    void Deliver(string item);
    string GetDeliveryInfo();
}

// Конкретні продукти
class CourierDelivery : IDelivery
{
    public void Deliver(string item) =>
        Console.WriteLine($"[Кур'єр] Доставляємо '{item}' до дверей клієнта");
    public string GetDeliveryInfo() => "Кур'єрська доставка: 1-2 дні, до 30 кг";
}

class PostDelivery : IDelivery
{
    public void Deliver(string item) =>
        Console.WriteLine($"[Пошта] Відправляємо '{item}' поштою");
    public string GetDeliveryInfo() => "Поштова доставка: 3-7 днів, до 50 кг";
}

class DroneDelivery : IDelivery
{
    public void Deliver(string item) =>
        Console.WriteLine($"[Дрон] Доставляємо '{item}' дроном за 2 години");
    public string GetDeliveryInfo() => "Дрон-доставка: 2 години, до 5 кг";
}

// Абстрактний творець (Creator)
abstract class DeliveryCreator
{
    // Фабричний метод
    public abstract IDelivery CreateDelivery();

    // Шаблонна логіка, що використовує фабричний метод
    public void ProcessOrder(string item)
    {
        IDelivery delivery = CreateDelivery();
        Console.WriteLine($"Інформація: {delivery.GetDeliveryInfo()}");
        delivery.Deliver(item);
    }
}

// Конкретні творці
class CourierDeliveryCreator : DeliveryCreator
{
    public override IDelivery CreateDelivery() => new CourierDelivery();
}

class PostDeliveryCreator : DeliveryCreator
{
    public override IDelivery CreateDelivery() => new PostDelivery();
}

class DroneDeliveryCreator : DeliveryCreator
{
    public override IDelivery CreateDelivery() => new DroneDelivery();
}

// ======================================================
// ПАТЕРН 2: АБСТРАКТНА ФАБРИКА (Abstract Factory)
// Створення пов'язаних об'єктів: упаковка + наклейка
// ======================================================

// Абстрактні продукти фабрики
interface IPackage
{
    string Describe();
}

interface ILabel
{
    string Print();
}

// Продукти для стандартного замовлення
class StandardPackage : IPackage
{
    public string Describe() => "Стандартна коробка 30x20x15 см";
}

class StandardLabel : ILabel
{
    public string Print() => "Наклейка: СТАНДАРТ — чорно-біла";
}

// Продукти для преміум замовлення
class PremiumPackage : IPackage
{
    public string Describe() => "Преміум подарункова коробка з бантом";
}

class PremiumLabel : ILabel
{
    public string Print() => "Наклейка: PREMIUM — золота фольга";
}

// Продукти для крихкого товару
class FragilePackage : IPackage
{
    public string Describe() => "Коробка з пінопластовим наповнювачем";
}

class FragileLabel : ILabel
{
    public string Print() => "Наклейка: КРИХКО — червона, велика";
}

// Абстрактна фабрика
interface IPackagingFactory
{
    IPackage CreatePackage();
    ILabel CreateLabel();
}

// Конкретні фабрики
class StandardPackagingFactory : IPackagingFactory
{
    public IPackage CreatePackage() => new StandardPackage();
    public ILabel CreateLabel() => new StandardLabel();
}

class PremiumPackagingFactory : IPackagingFactory
{
    public IPackage CreatePackage() => new PremiumPackage();
    public ILabel CreateLabel() => new PremiumLabel();
}

class FragilePackagingFactory : IPackagingFactory
{
    public IPackage CreatePackage() => new FragilePackage();
    public ILabel CreateLabel() => new FragileLabel();
}

// Клієнт абстрактної фабрики
class OrderPacker
{
    private readonly IPackagingFactory _factory;

    public OrderPacker(IPackagingFactory factory)
    {
        _factory = factory;
    }

    public void PackOrder(string orderName)
    {
        IPackage package = _factory.CreatePackage();
        ILabel label = _factory.CreateLabel();
        Console.WriteLine($"Пакування замовлення: {orderName}");
        Console.WriteLine($"  Упаковка: {package.Describe()}");
        Console.WriteLine($"  Наклейка: {label.Print()}");
    }
}

// ======================================================
// ДЕМОНСТРАЦІЯ
// ======================================================

class Program
{
    static void Main()
    {
        Console.WriteLine("=== ЛР 1: Factory Method + Abstract Factory ===\n");

        // --- Factory Method ---
        Console.WriteLine("--- Фабричний Метод (Factory Method) ---");
        Console.WriteLine("Замовлення 1: Телефон (кур'єрська доставка)");
        DeliveryCreator creator = new CourierDeliveryCreator();
        creator.ProcessOrder("Телефон Samsung");

        Console.WriteLine("\nЗамовлення 2: Книга (поштова доставка)");
        creator = new PostDeliveryCreator();
        creator.ProcessOrder("Книга 'Clean Code'");

        Console.WriteLine("\nЗамовлення 3: Листи (доставка дроном)");
        creator = new DroneDeliveryCreator();
        creator.ProcessOrder("Термінові документи");

        // --- Abstract Factory ---
        Console.WriteLine("\n--- Абстрактна Фабрика (Abstract Factory) ---");

        OrderPacker packer;

        packer = new OrderPacker(new StandardPackagingFactory());
        packer.PackOrder("Замовлення #101");

        Console.WriteLine();
        packer = new OrderPacker(new PremiumPackagingFactory());
        packer.PackOrder("Замовлення #102 (подарунок)");

        Console.WriteLine();
        packer = new OrderPacker(new FragilePackagingFactory());
        packer.PackOrder("Замовлення #103 (ваза)");

        Console.WriteLine("\nГотово!");
    }
}
