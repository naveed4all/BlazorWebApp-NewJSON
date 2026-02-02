using BlazorAuthJsonApp.Components;
using BlazorAuthJsonApp.Middleware;
using BlazorAuthJsonApp.Middlewares;
using BlazorAuthJsonApp.Services;
using BlazorAuthJsonApp.Services.Gateway;
using BlazorAuthJsonApp.Services.Interfaces;
using BlazorAuthJsonApp.Services.Security;
using BlazorAuthJsonApp.Services.StateManagement;
using FluentValidation;
//using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Web;
using Radzen;
using System.Net.Http;

var builder = WebApplication.CreateBuilder(args);

// Add configuration
builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add HTTP context accessor
builder.Services.AddHttpContextAccessor();

// Add distributed memory cache for session storage
builder.Services.AddDistributedMemoryCache();

// Add session services with proper configuration
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.None
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Name = ".BlazorAuth.Session";
});

// Add memory cache for server-side token caching
builder.Services.AddMemoryCache();

// Add Global Services
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IMessageHeaderService, MessageHeaderService>();
builder.Services.AddScoped<IAppStateService, AppStateService>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IJsonSchemaService, JsonSchemaService>();
builder.Services.AddScoped<ISchemaFormMapper, SchemaFormMapper>();
builder.Services.AddScoped<IApiGatewayService, ApiGatewayService>();
// Register the DelegatingHandler as scoped
builder.Services.AddScoped<HeaderDelegatingHandler>();


// Configure HttpClient for AuthenticationService with the handler
builder.Services.AddHttpClient<IAuthenticationService, AuthenticationService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiSettings:BaseUrl"]);
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddHttpMessageHandler<HeaderDelegatingHandler>();

//builder.Services.AddHttpClient<IApiGatewayService, ApiGatewayService>(client =>
//{
//    client.BaseAddress = new Uri(builder.Configuration["ApiSettings:GatewayUrl"]
//        ?? builder.Configuration["ApiSettings:BaseUrl"]
//        ?? "http://localhost:5000");
//    client.Timeout = TimeSpan.FromSeconds(30);
//})
//.AddHttpMessageHandler<HeaderDelegatingHandler>();

// Register HttpClient for schema service (no auth needed)
builder.Services.AddHttpClient<IJsonSchemaService, JsonSchemaService>((provider, client) =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});


// Fixed Schemas Directory
//var schemasDir = Path.Combine(builder.Environment.ContentRootPath, "Schemas");
//if (!Directory.Exists(schemasDir)) Directory.CreateDirectory(schemasDir);

//// DTOs Directory
//var dtosDir = Path.Combine(builder.Environment.ContentRootPath, "Models", "DTOs");
//if (!Directory.Exists(dtosDir)) Directory.CreateDirectory(dtosDir);


// Radzen Services
builder.Services.AddRadzenComponents();
builder.Services.AddRadzenCookieThemeService(options =>
{
    options.Name = "BlazorJsonSchemaAuthTheme";
    options.Duration = TimeSpan.FromDays(365);
});
builder.Services.AddScoped<DialogService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<TooltipService>();
builder.Services.AddScoped<ContextMenuService>();


// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// Logging
// Add Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.SetMinimumLevel(LogLevel.Information);
builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));

if (builder.Environment.IsDevelopment())
{
    builder.Logging.SetMinimumLevel(LogLevel.Debug);
}
else
{
    builder.Logging.SetMinimumLevel(LogLevel.Information);
}

var app = builder.Build();

//app.UseMiddleware<HeaderInjectionMiddleware>();
// Middleware Pipeline
app.UseMiddleware<GlobalExceptionMiddleware>();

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

// Enable session middleware
app.UseSession();

// Add Custom Middleware
app.UseMiddleware<AuthTokenMiddleware>();
app.UseMiddleware<RequestContextMiddleware>();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add Health Check Endpoint
app.MapGet("/health", () => Results.Json(new
{
    status = "healthy",
    timestamp = DateTime.UtcNow,
    service = "BlazorJsonSchemaAuth",
    version = "1.0.0"
}));

// Add Readiness Check
app.MapGet("/ready", async (ITokenService tokenService) =>
{
    var isTokenValid = await tokenService.IsTokenValidAsync();
    return Results.Json(new
    {
        ready = true,
        tokenValid = isTokenValid,
        timestamp = DateTime.UtcNow
    });
});

app.Run();








