using BlazorWebApp.Components;
using BlazorWebApp.Middlewares;

//using BlazorWebApp.Data;
using BlazorWebApp.Services;
using Microsoft.EntityFrameworkCore;
using Radzen;

var builder = WebApplication.CreateBuilder(args);


builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(); 

builder.Services.AddHttpContextAccessor();
builder.Services.AddRadzenComponents();

// Register services
builder.Services.AddScoped<JsonSchemaParser>();
builder.Services.AddScoped<FormValidator>();
builder.Services.AddScoped<SchemaLoaderService>();
builder.Services.AddScoped<JsonStructureValidatorService>();
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<DialogService>();

// Add DbContext
//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseMiddleware<MessageHeaderMiddleware>();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapBlazorHub();

app.Run();
