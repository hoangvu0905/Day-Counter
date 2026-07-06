using Annum.Core.Calendar;
using Annum.Core.Interfaces;
using Annum.Core.Services;
using Annum.Web;
using Annum.Web.Services;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API base address (from wwwroot/appsettings.json). Falls back to a common dev HTTPS port.
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7233/";
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });

builder.Services.AddBlazoredLocalStorage();

// Core domain services — reused directly in the browser (no Infrastructure/EF here).
builder.Services.AddSingleton<IDateTimeProvider, WebDateTimeProvider>();
builder.Services.AddSingleton<ILunarCalendarConverter, LunarCalendarConverter>();
builder.Services.AddSingleton<IHolidayProvider, VietnameseHolidayProvider>();
builder.Services.AddSingleton<IDayCountingService, DayCountingService>();
builder.Services.AddSingleton<ICalendarService, CalendarService>();

// Web-specific services.
builder.Services.AddScoped<LocalizationService>();
builder.Services.AddScoped<ILocalCounterStore, LocalCounterStore>();
builder.Services.AddScoped<ISyncService, WebSyncService>();
builder.Services.AddScoped<ClientAuthService>();

await builder.Build().RunAsync();
