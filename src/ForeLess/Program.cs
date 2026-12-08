using ForeLess;
using ForeLess.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// One HttpClient for the app's own files (deals.json) and the public APIs it calls.
builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
    Timeout = TimeSpan.FromSeconds(45)
});

builder.Services.AddScoped<GeoService>();
builder.Services.AddScoped<CourseService>();
builder.Services.AddScoped<DealService>();
builder.Services.AddScoped<ScorecardService>();
builder.Services.AddScoped<LiveRatesService>();
builder.Services.AddScoped<SearchState>();

await builder.Build().RunAsync();
