using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace WarehouseInventory
{
    public enum MoveType { In, Out }

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int Stock { get; set; }
        public decimal Price { get; set; }
    }

    public class Movement
    {
        public int Id { get; set; }
        public DateTime Time { get; set; }
        public int ProductId { get; set; }
        public MoveType Type { get; set; }
        public int Quantity { get; set; }
        public string Comment { get; set; } = string.Empty;
    }

    class Program
    {
        const string ProductsFile = "products.txt";
        const string MovementsFile = "movements.txt";

        static void Main(string[] args)
        {
            List<Product> products = new List<Product>();
            List<Movement> movements = new List<Movement>();

            if (File.Exists(ProductsFile) && File.Exists(MovementsFile))
            {
                LoadData(products, movements);
                Console.WriteLine("Данные успешно загружены из файлов.");
            }
            else
            {
                GenerateSeedData(products, movements);
                Console.WriteLine("Тестовые данные сгенерированы.");
            }

            bool isRunning = true;
            while (isRunning)
            {
                ShowMenu();
                int choice = ReadInt("Выберите пункт меню", 0, 9);

                Console.WriteLine();
                switch (choice)
                {
                    case 1: AddProduct(products); break;
                    case 2: PrintProducts(products); break;
                    case 3: AddMovement(products, movements, MoveType.In); break;
                    case 4: AddMovement(products, movements, MoveType.Out); break;
                    case 5: PrintMovementsForProduct(products, movements); break;
                    case 6: SearchProduct(products); break;
                    case 7: CategoryReport(products); break;
                    case 8: InventoryThreshold(products); break;
                    case 9: SortProducts(products); break;
                    case 0:
                        SaveData(products, movements);
                        isRunning = false;
                        Console.WriteLine("Данные сохранены. До свидания!");
                        break;
                }
                if (isRunning)
                {
                    Console.WriteLine("\nНажмите любую клавишу для продолжения...");
                    Console.ReadKey(true);
                    Console.Clear();
                }
            }
        }


        static void ShowMenu()
        {
            Console.WriteLine("=== СКЛАДСКОЙ УЧЕТ ===");
            Console.WriteLine("1. Добавить товар");
            Console.WriteLine("2. Показать все товары");
            Console.WriteLine("3. Приход товара");
            Console.WriteLine("4. Расход товара");
            Console.WriteLine("5. История операций по товару");
            Console.WriteLine("6. Поиск товара по названию");
            Console.WriteLine("7. Отчёт по категориям");
            Console.WriteLine("8. Инвентаризация (показать остатки ниже нормы)");
            Console.WriteLine("9. Сортировка товаров");
            Console.WriteLine("0. Сохранить и выйти");
            Console.WriteLine("======================");
        }

        static int ReadInt(string prompt, int min, int max = int.MaxValue)
        {
            while (true)
            {
                Console.Write($"{prompt} ({min}..{(max == int.MaxValue ? "∞" : max)}): ");
                if (int.TryParse(Console.ReadLine(), out int result) && result >= min && result <= max)
                    return result;
                Console.WriteLine("Ошибка: некорректный ввод. Попробуйте снова.");
            }
        }

        static decimal ReadDecimal(string prompt, decimal min)
        {
            while (true)
            {
                Console.Write($"{prompt} (> {min}): ");
                if (decimal.TryParse(Console.ReadLine(), out decimal result) && result > min)
                    return result;
                Console.WriteLine("Ошибка: некорректный ввод. Попробуйте снова.");
            }
        }

        static string ReadNonEmpty(string prompt)
        {
            while (true)
            {
                Console.Write($"{prompt}: ");
                string? input = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(input))
                    return input.Trim();
                Console.WriteLine("Ошибка: строка не может быть пустой.");
            }
        }

        static void AddProduct(List<Product> products)
        {
            Console.WriteLine("--- ДОБАВЛЕНИЕ ТОВАРА ---");
            string name;
            while (true)
            {
                name = ReadNonEmpty("Название товара");
                if (products.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                    Console.WriteLine("Ошибка: Товар с таким названием уже существует.");
                else
                    break;
            }

            string category = ReadNonEmpty("Категория");
            decimal price = ReadDecimal("Цена", 0);

            int nextId = products.Count > 0 ? products.Max(p => p.Id) + 1 : 1;

            products.Add(new Product { Id = nextId, Name = name, Category = category, Price = price, Stock = 0 });
            Console.WriteLine($"Товар '{name}' успешно добавлен с ID: {nextId}. Начальный остаток: 0.");
        }

        static void PrintProducts(IEnumerable<Product> productList)
        {
            Console.WriteLine("--- СПИСОК ТОВАРОВ ---");
            Console.WriteLine($"{"Id",-4} | {"Название",-20} | {"Категория",-15} | {"Остаток",-7} | {"Цена",-10}");
            Console.WriteLine(new string('-', 66));

            if (!productList.Any())
            {
                Console.WriteLine("Склад пуст.");
                return;
            }

            foreach (var p in productList)
            {
                Console.WriteLine($"{p.Id,-4} | {p.Name,-20} | {p.Category,-15} | {p.Stock,-7} | {p.Price,-10:C2}");
            }
        }

        static void AddMovement(List<Product> products, List<Movement> movements, MoveType type)
        {
            Console.WriteLine($"--- {(type == MoveType.In ? "ПРИХОД" : "РАСХОД")} ТОВАРА ---");
            int productId = ReadInt("Введите ID товара", 1);

            Product? product = products.FirstOrDefault(p => p.Id == productId);
            if (product == null)
            {
                Console.WriteLine("Ошибка: Товар с таким ID не найден.");
                return;
            }

            int quantity = ReadInt("Количество", 1);

            if (type == MoveType.Out && product.Stock - quantity < 0)
            {
                Console.WriteLine($"Ошибка: Недостаточно товара на складе. В наличии: {product.Stock}, запрошено: {quantity}. Операция отклонена.");
                return;
            }

            Console.Write("Комментарий (можно пусто): ");
            string? comment = Console.ReadLine();

            if (type == MoveType.In) product.Stock += quantity;
            else product.Stock -= quantity;

            int nextMoveId = movements.Count > 0 ? movements.Max(m => m.Id) + 1 : 1;
            movements.Add(new Movement
            {
                Id = nextMoveId,
                ProductId = productId,
                Time = DateTime.Now,
                Type = type,
                Quantity = quantity,
                Comment = comment ?? string.Empty
            });

            Console.WriteLine("Операция успешно проведена!");
        }

        static void PrintMovementsForProduct(List<Product> products, List<Movement> movements)
        {
            int productId = ReadInt("Введите ID товара для просмотра истории", 1);
            Product? product = products.FirstOrDefault(p => p.Id == productId);
            if (product == null)
            {
                Console.WriteLine("Ошибка: Товар не найден.");
                return;
            }

            Console.WriteLine($"--- ИСТОРИЯ ОПЕРАЦИЙ: {product.Name} ---");
            var prodMovements = movements.Where(m => m.ProductId == productId).OrderByDescending(m => m.Time).ToList();

            if (!prodMovements.Any())
            {
                Console.WriteLine("Операций не найдено.");
                return;
            }

            Console.WriteLine($"{"Время",-20} | {"Тип",-6} | {"Кол-во",-7} | Комментарий");
            Console.WriteLine(new string('-', 60));
            foreach (var m in prodMovements)
            {
                string typeStr = m.Type == MoveType.In ? "Приход" : "Расход";
                Console.WriteLine($"{m.Time:dd.MM.yyyy HH:mm:ss} | {typeStr,-6} | {m.Quantity,-7} | {m.Comment}");
            }
        }

        static void SearchProduct(List<Product> products)
        {
            string query = ReadNonEmpty("Введите часть названия для поиска").ToLower();
            var results = products.Where(p => p.Name.ToLower().Contains(query)).ToList();

            if (results.Any()) PrintProducts(results);
            else Console.WriteLine("Товары не найдены.");
        }

        static void CategoryReport(List<Product> products)
        {
            Console.WriteLine("--- ОТЧЁТ ПО КАТЕГОРИЯМ ---");

            Dictionary<string, (int ProductCount, int TotalStock, decimal TotalValue)> report = new();

            foreach (var p in products)
            {
                if (!report.ContainsKey(p.Category))
                    report[p.Category] = (0, 0, 0m);

                var current = report[p.Category];
                report[p.Category] = (
                    current.ProductCount + 1,
                    current.TotalStock + p.Stock,
                    current.TotalValue + (p.Stock * p.Price)
                );
            }

            Console.WriteLine($"{"Категория",-15} | {"Видов товаров",-13} | {"Общий остаток",-13} | {"Общая стоимость"}");
            Console.WriteLine(new string('-', 70));

            foreach (var kvp in report)
            {
                Console.WriteLine($"{kvp.Key,-15} | {kvp.Value.ProductCount,-13} | {kvp.Value.TotalStock,-13} | {kvp.Value.TotalValue:C2}");
            }
        }


        static void InventoryThreshold(List<Product> products)
        {
            int threshold = ReadInt("Введите минимальный порог остатка", 0);
            var lowStock = products.Where(p => p.Stock < threshold).ToList();
            Console.WriteLine($"--- ТОВАРЫ С ОСТАТКОМ НИЖЕ {threshold} ---");
            PrintProducts(lowStock);
        }

        static void SortProducts(List<Product> products)
        {
            var sorted = products.OrderBy(p => p.Category).ThenByDescending(p => p.Stock * p.Price).ToList();
            Console.WriteLine("--- ТОВАРЫ (СОРТИРОВКА: Категория -> Стоимость остатка убыв.) ---");
            PrintProducts(sorted);
        }

        static void SaveData(List<Product> products, List<Movement> movements)
        {
            var prodLines = products.Select(p => $"{p.Id};{p.Name};{p.Category};{p.Stock};{p.Price}");
            File.WriteAllLines(ProductsFile, prodLines);

            var movLines = movements.Select(m => $"{m.Id};{m.Time.Ticks};{m.ProductId};{m.Type};{m.Quantity};{m.Comment}");
            File.WriteAllLines(MovementsFile, movLines);
        }

        static void LoadData(List<Product> products, List<Movement> movements)
        {
            foreach (var line in File.ReadAllLines(ProductsFile))
            {
                var parts = line.Split(';');
                if (parts.Length >= 5)
                {
                    products.Add(new Product
                    {
                        Id = int.Parse(parts[0]),
                        Name = parts[1],
                        Category = parts[2],
                        Stock = int.Parse(parts[3]),
                        Price = decimal.Parse(parts[4])
                    });
                }
            }

            foreach (var line in File.ReadAllLines(MovementsFile))
            {
                var parts = line.Split(';');
                if (parts.Length >= 6)
                {
                    movements.Add(new Movement
                    {
                        Id = int.Parse(parts[0]),
                        Time = new DateTime(long.Parse(parts[1])),
                        ProductId = int.Parse(parts[2]),
                        Type = Enum.Parse<MoveType>(parts[3]),
                        Quantity = int.Parse(parts[4]),
                        Comment = parts[5]
                    });
                }
            }
        }

        static void GenerateSeedData(List<Product> products, List<Movement> movements)
        {
            products.Add(new Product { Id = 1, Name = "Ноутбук Dell", Category = "Электроника", Price = 50000, Stock = 0 });
            products.Add(new Product { Id = 2, Name = "Мышь Logitech", Category = "Электроника", Price = 1500, Stock = 0 });
            products.Add(new Product { Id = 3, Name = "Стол офисный", Category = "Мебель", Price = 8000, Stock = 0 });
            products.Add(new Product { Id = 4, Name = "Стул IKEA", Category = "Мебель", Price = 3000, Stock = 0 });
            products.Add(new Product { Id = 5, Name = "Бумага А4", Category = "Канцтовары", Price = 400, Stock = 0 });

            void LogMovement(int pId, MoveType type, int qty, string comment)
            {
                var p = products.First(x => x.Id == pId);
                if (type == MoveType.Out && p.Stock < qty)
                {
                    Console.WriteLine($"[Система]: ОШИБКА! Отклонен расход {qty} шт. для '{p.Name}'. В наличии: {p.Stock}.");
                    return;
                }

                if (type == MoveType.In) p.Stock += qty;
                else p.Stock -= qty;

                movements.Add(new Movement
                {
                    Id = movements.Count + 1,
                    ProductId = pId,
                    Type = type,
                    Quantity = qty,
                    Comment = comment,
                    Time = DateTime.Now.AddMinutes(-new Random().Next(1, 100))
                });
            }

            LogMovement(1, MoveType.In, 10, "Поставка от дистрибьютора");
            LogMovement(2, MoveType.In, 50, "Покупка оптом");
            LogMovement(5, MoveType.In, 100, "Запас на месяц");
            LogMovement(1, MoveType.Out, 2, "Продажа розничная");
            LogMovement(2, MoveType.Out, 5, "Выдача в офис");

            LogMovement(3, MoveType.Out, 1, "Попытка продать отсутствующий стол");
        }
    }
}