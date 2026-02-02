using BlazorAuthJsonApp.Components;
using BlazorAuthJsonApp.Services;
using FluentValidation;
//using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Web;
using Radzen;
using System.Net.Http;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add HttpContextAccessor (required for middleware/handler to access context)
builder.Services.AddHttpContextAccessor();

// Register the DelegatingHandler as scoped
builder.Services.AddScoped<HeaderDelegatingHandler>();

// HttpClient Configuration
//builder.Services.AddScoped(sp => new HttpClient
//{
//    BaseAddress = new Uri(builder.Configuration["ApiSettings:BaseUrl"]),
//    Timeout = TimeSpan.FromSeconds(30)
//});

// Configure HttpClient for AuthenticationService with the handler
builder.Services.AddHttpClient<IAuthenticationService, AuthenticationService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiSettings:BaseUrl"]);
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddHttpMessageHandler<HeaderDelegatingHandler>();

// Fixed Schemas Directory
//var schemasDir = Path.Combine(builder.Environment.ContentRootPath, "Schemas");
//if (!Directory.Exists(schemasDir)) Directory.CreateDirectory(schemasDir);

//// DTOs Directory
//var dtosDir = Path.Combine(builder.Environment.ContentRootPath, "Models", "DTOs");
//if (!Directory.Exists(dtosDir)) Directory.CreateDirectory(dtosDir);

// Core Services
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IJsonSchemaService, JsonSchemaService>();
builder.Services.AddScoped<ISchemaFormMapper, SchemaFormMapper>();

// Radzen Services
builder.Services.AddRadzenComponents();
builder.Services.AddRadzenCookieThemeService(options =>
{
    options.Name = "BlazorJsonSchemaAuthTheme";
    options.Duration = TimeSpan.FromDays(365);
});

// Caching
builder.Services.AddMemoryCache();

// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// Logging
builder.Logging.SetMinimumLevel(LogLevel.Information);
builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.UseMiddleware<HeaderInjectionMiddleware>();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();








