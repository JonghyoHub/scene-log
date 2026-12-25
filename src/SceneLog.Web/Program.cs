using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SceneLog.Web;
using SceneLog.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<BrowserStorage>();
builder.Services.AddScoped<WatchStore>();
builder.Services.AddScoped<PlayTimeStore>();
builder.Services.AddScoped<FavoriteStore>();
builder.Services.AddScoped<HiddenStore>();
builder.Services.AddScoped<SettingsStore>();
builder.Services.AddScoped<BingeHistory>();
builder.Services.AddScoped<ListState>();
builder.Services.AddScoped<SyncService>();

await builder.Build().RunAsync();
