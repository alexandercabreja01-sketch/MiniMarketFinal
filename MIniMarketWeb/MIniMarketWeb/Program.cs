using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MIniMarketWeb.Datos;

// Usamos el punto como separador decimal (12.50) sin importar el idioma de Windows
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// 1. Guardamos la cadena de conexión (de appsettings.json) para usarla en BaseDatos
BaseDatos.Cadena = builder.Configuration.GetConnectionString("CadenaSQL");

// 2. Login con cookies: si no has iniciado sesión, te manda a /Acceso/Login
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.LoginPath = "/Acceso/Login";
        opciones.AccessDeniedPath = "/Home/Index";   // si un Cajero entra donde no debe, vuelve al inicio
        opciones.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });

// 3. Session: aquí se guarda el carrito de compras de cada cajero
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();

// 4. MVC (y protección contra formularios falsos en todos los POST)
builder.Services.AddControllersWithViews(opciones =>
{
    opciones.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();   // ¿quién eres?
app.UseAuthorization();    // ¿qué puedes hacer?

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");   // Home exige sesión: sin login te manda al Login

app.Run();
