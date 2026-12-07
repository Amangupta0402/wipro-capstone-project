using EventManagement.Web;
using EventManagement.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API base address: same origin when hosted by the API (default); override in wwwroot/appsettings.json
// ("ApiBaseUrl") when the SPA is deployed separately, e.g. to Azure Static Web Apps.
var apiBase = builder.Configuration["ApiBaseUrl"];
var baseAddress = string.IsNullOrWhiteSpace(apiBase) ? builder.HostEnvironment.BaseAddress : apiBase;
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(baseAddress) });

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<TokenStorage>();
builder.Services.AddScoped<JwtAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthStateProvider>());
builder.Services.AddScoped<ApiClient>();
builder.Services.AddScoped<ClientTime>();

var host = builder.Build();
await host.Services.GetRequiredService<ClientTime>().InitAsync();
await host.RunAsync();
