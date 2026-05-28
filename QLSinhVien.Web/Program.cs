using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using QLSinhVien.Web;
using QLSinhVien.Web.Security;
using QLSinhVien.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("http://localhost:5200/") });
// Base URL cho tất cả API call từ Blazor WASM

builder.Services.AddMudServices();
builder.Services.AddBlazoredLocalStorage();
builder.Services.AddAuthorizationCore();

// JWT auth state
builder.Services.AddScoped<JwtAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthStateProvider>());

// API services

builder.Services.AddScoped<AuthApi>();
builder.Services.AddScoped<SinhVienApi>();
builder.Services.AddScoped<GiangVienApi>();
builder.Services.AddScoped<AdminApi>();


await builder.Build().RunAsync();
