using System.Globalization;
namespace FileAnalyzerApp
{
    public class Sale
    {
        public string ProductName { get; set; }
        public DateTime DateOfSale { get; set; }
        public decimal SalesAmount { get; set; }

        public Sale(string productName, DateTime dateOfSale, decimal salesAmount)
        {
            ProductName = productName;
            DateOfSale = dateOfSale;
            SalesAmount = salesAmount;
        }
    }
    public static class FileService
    {
        public static List<Sale> ReadSalesData(string filePath)
        {
            var sales = new List<Sale>();

            try
            {
                if (!File.Exists(filePath))
                    throw new FileNotFoundException($"File not found: {filePath}");

                foreach (string raw in File.ReadAllLines(filePath))
                {
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    var parts = raw.Split(',');
                    if (parts.Length < 3) continue;

                    string product = parts[0].Trim();

                    if (!DateTime.TryParseExact(parts[1].Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                        continue;
                    if (!decimal.TryParse(parts[2].Trim(), NumberStyles.Number | NumberStyles.AllowCurrencySymbol, CultureInfo.InvariantCulture, out decimal amount))
                        continue;

                    sales.Add(new Sale(product, date, amount));
                }
            }
            catch (Exception)
            {
                throw new Exception("Error reading the sales data file.");
            }

            return sales;
        }
        public static void WriteSalesData(string filePath, List<string> lines)
        {
            try
            {
                File.WriteAllLines(filePath, lines);
            }
            catch (Exception)
            {
                throw new Exception("Error writing the sales data file.");
            }
        }
    }
    public static class SalesAnalyzer
    {
        public static void DisplayTotalSalesByProduct(List<Sale> sales, string title)
        {
            Console.WriteLine($"\n{title}");
            var result = sales
                .GroupBy(s => s.ProductName)
                .Select(g => new { Product = g.Key, Total = g.Sum(x => x.SalesAmount) })
                .OrderByDescending(x => x.Total);

            foreach (var item in result)
                Console.WriteLine($"{item.Product}: ${item.Total:N2}");
        }
        public static void DisplayTotalSalesByMonth(List<Sale> sales, string title)
        {
            Console.WriteLine($"\n{title}");
            var result = sales
                .GroupBy(s => s.DateOfSale.ToString("MMMM", CultureInfo.InvariantCulture))
                .Select(g => new { Month = g.Key, Total = g.Sum(x => x.SalesAmount) })
                .OrderByDescending(x => x.Total);

            foreach (var item in result)
                Console.WriteLine($"{item.Month}: ${item.Total:N2}");
        }
        public static List<Sale> FilterSales(List<Sale> sales, List<string> filters)
        {
            var normalized = filters
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Select(f => f.Trim())
                .ToList();

            if (!normalized.Any()) return new List<Sale>();

            return sales
                .Where(s => normalized.Any(f => s.ProductName.Equals(f, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }
    }
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                Console.Write("Enter the input file path: ");
                string inputPath = Console.ReadLine()?.Trim() ?? "";

                Console.Write("Enter the output file path: ");
                string outputPath = Console.ReadLine()?.Trim() ?? "";

                var sales = FileService.ReadSalesData(inputPath);

                SalesAnalyzer.DisplayTotalSalesByProduct(sales, "Total sales by Product:");
                SalesAnalyzer.DisplayTotalSalesByMonth(sales, "Total sales by Month:");

                Console.Write("\nEnter search strings separated by commas: ");
                string searchLine = Console.ReadLine() ?? "";
                var searchStrings = searchLine.Split(',')
                                              .Select(s => s.Trim())
                                              .Where(s => !string.IsNullOrEmpty(s))
                                              .ToList();

                var filtered = SalesAnalyzer.FilterSales(sales, searchStrings);

                SalesAnalyzer.DisplayTotalSalesByProduct(filtered, "Total sales by Filtered product:");
                SalesAnalyzer.DisplayTotalSalesByMonth(filtered, "Total sales by Filtered product group by Month:");

                var lines = new List<string>
                {
                    $"Filtered product(s): {string.Join(", ", searchStrings)}",
                    "",
                    "Products Information:"
                };

                foreach (var s in filtered)
                    lines.Add($"{s.ProductName}, {s.DateOfSale:MM/dd/yyyy}, {s.SalesAmount:N2}");

                lines.Add("");
                lines.Add("Total sales by Filtered product:");
                var productTotals = filtered
                    .GroupBy(s => s.ProductName)
                    .OrderByDescending(g => g.Sum(x => x.SalesAmount))
                    .Select(g => $"{g.Key}: ${g.Sum(x => x.SalesAmount):N2}");
                lines.AddRange(productTotals);

                lines.Add("");
                lines.Add("Total sales by Filtered product group by Month:");
                var monthTotals = filtered
                    .GroupBy(s => s.DateOfSale.ToString("MMMM", CultureInfo.InvariantCulture))
                    .OrderByDescending(g => g.Sum(x => x.SalesAmount))
                    .Select(g => $"{g.Key}: ${g.Sum(x => x.SalesAmount):N2}");
                lines.AddRange(monthTotals);

                FileService.WriteSalesData(outputPath, lines);

                Console.WriteLine($"\nThe output is successfully saved to {outputPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("\nError: " + ex.Message);
            }
        }
    }
}
