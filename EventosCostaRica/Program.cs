using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Configuracion;
using EventosCostaRica.Filtros;
using EventosCostaRica.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Todos los POST del MVC (login, registro, logout) validan el token antiforgery (proteccion CSRF)
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    // Filtro global (Unidad 6): cierra la sesion de usuarios que el administrador inactivo
    options.Filters.Add<FiltroUsuarioActivo>();
});

// Repositorios, servicios, Identity, AutoMapper y BD (registro compartido con la API)
builder.Services.AgregarEventosCostaRica(builder.Configuration);

// Cookies de ASP.NET Identity para la sesion de la Web
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Cuenta/Login";
    options.LogoutPath = "/Cuenta/Logout";
    options.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
});
// Si el administrador inactiva a un usuario se cambia su SecurityStamp: la cookie se revalida cada minuto
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));

// Todo requiere sesion salvo lo marcado con [AllowAnonymous] (cartelera, detalle, login y registro)
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

var app = builder.Build();

// Aplica las migraciones (Code First) y carga los datos semilla
await app.Services.InicializarBaseDatosAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseMiddleware<MiddlewareGlobalExceptionHandler>();

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Los archivos estaticos (css, js, librerias) son publicos
app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program { }
