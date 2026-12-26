using System.Globalization;
using InvoiceDesk.Core;
using InvoiceDesk.Web;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddSingleton(DemoExport.Store);
await builder.Build().RunAsync();

/// <summary>The server app has an export URL; here the page calls this and downloads the text.</summary>
public static class DemoExport
{
    public static readonly InvoiceStore Store = new();

    [JSInvokable]
    public static string Csv(string from, string to, string customer) => InvoiceStore.ToCsv(
        Store.GetInvoices(DateTime.Parse(from, CultureInfo.InvariantCulture), DateTime.Parse(to, CultureInfo.InvariantCulture), customer));
}
