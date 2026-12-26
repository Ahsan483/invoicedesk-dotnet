using System.Globalization;
using System.Text;

namespace InvoiceDesk.Core;

/// <summary>
/// In-memory stand-in for the SQLite store, with the same methods and rules.
/// Everything resets when the page is reloaded.
/// </summary>
public sealed class InvoiceStore
{
    private readonly List<Product> _products = new();
    private readonly List<Customer> _customers = new();
    private readonly List<Invoice> _invoices = new();

    public InvoiceStore() => SeedData.Fill(this);

    public List<Product> GetProducts(string? search = null)
    {
        var q = search?.Trim() ?? "";
        bool Has(string s) => s.Contains(q, StringComparison.OrdinalIgnoreCase);
        return _products.Where(p => q == "" || Has(p.Name) || Has(p.Sku) || Has(p.Category))
            .OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
    }

    public void SaveProduct(Product p)
    {
        if (string.IsNullOrWhiteSpace(p.Name)) throw new ArgumentException("Product name is required.");
        if (p.Price < 0) throw new ArgumentException("Price cannot be negative.");
        if (_products.Any(x => x.Id != p.Id && x.Sku == p.Sku)) throw new InvalidOperationException($"SKU {p.Sku} is already used.");
        if (p.Id == 0) _products.Add(p with { Id = _products.Count + 1 });
        else _products[_products.FindIndex(x => x.Id == p.Id)] = p;
    }

    public List<Customer> GetCustomers() => _customers.OrderBy(c => c.Name, StringComparer.Ordinal).ToList();

    public int AddCustomer(string name, string city, string phone)
    {
        _customers.Add(new Customer(_customers.Count + 1, name, city, phone));
        return _customers.Count;
    }

    /// <summary>Checks every line first, so a refused invoice changes nothing.</summary>
    public int SaveInvoice(Invoice inv)
    {
        if (inv.Lines.Count == 0) throw new InvalidOperationException("An invoice needs at least one line.");
        foreach (var g in inv.Lines.GroupBy(l => l.ProductId))
        {
            var p = _products.First(x => x.Id == g.Key);
            if (p.Stock < g.Sum(l => l.Quantity)) throw new InvalidOperationException($"Only {p.Stock} x {p.Name} left in stock.");
        }
        foreach (var l in inv.Lines)
        {
            var i = _products.FindIndex(x => x.Id == l.ProductId);
            _products[i] = _products[i] with { Stock = _products[i].Stock - l.Quantity };
        }
        inv.Id = _invoices.Count + 1;
        inv.CustomerName = _customers.First(c => c.Id == inv.CustomerId).Name;
        _invoices.Add(inv);
        return inv.Id;
    }

    public List<Invoice> GetInvoices(DateTime? from = null, DateTime? to = null, string? customer = null)
    {
        var q = customer?.Trim() ?? "";
        return _invoices.Where(i => (from is null || i.Date >= from.Value.Date) && (to is null || i.Date.Date <= to.Value.Date)
                && i.CustomerName.Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(i => i.Date).ThenByDescending(i => i.Id).ToList();
    }

    public Invoice? GetInvoice(int id) => _invoices.FirstOrDefault(i => i.Id == id);

    public DashboardStats GetDashboard(DateTime today)
    {
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var recent = GetInvoices(today.Date.AddDays(-40), today.Date);
        var month = recent.Where(i => i.Date >= monthStart).ToList();
        var days = Enumerable.Range(0, 14).Select(k => today.Date.AddDays(-13 + k))
            .Select(d => new DailyRevenue(d, recent.Where(i => i.Date.Date == d).Sum(i => i.Total))).ToList();
        return new DashboardStats(month.Sum(i => i.Total), month.Count, GetProducts().Count(p => p.IsLowStock),
                                  GetCustomers().Count, days);
    }

    /// <summary>CSV export, one row per invoice. Quotes fields so commas in names are safe.</summary>
    public static string ToCsv(IEnumerable<Invoice> invoices)
    {
        static string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder("Number,Date,Customer,Items,Subtotal,Tax,Total\n");
        foreach (var i in invoices)
            sb.AppendLine(string.Join(",", i.Number, i.Date.ToString("yyyy-MM-dd"), Q(i.CustomerName),
                i.Lines.Sum(l => l.Quantity), i.Subtotal.ToString("0.00", CultureInfo.InvariantCulture),
                i.Tax.ToString("0.00", CultureInfo.InvariantCulture), i.Total.ToString("0.00", CultureInfo.InvariantCulture)));
        return sb.ToString();
    }
}
