using Gestion2.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// === CONFIGURACIÓN DE AUTENTICACIÓN POR COOKIES ===
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Ruta a donde redirigir al usuario no autorizado
        options.LoginPath = "/Home/Login";
        // Mensaje que quieres que regrese (se almacena en la Query String o en TempData)
        options.AccessDeniedPath = "/Home/Login";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        // Opcional: Nombre de la cookie
        options.Cookie.Name = "MemoAuth";
    });

// Configuración de Sesión (MANTENER para almacenar datos auxiliares)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// *** CRUCIAL: Deben estar en este orden ***
// La Sesión va después de Routing.
app.UseSession();
// Authentication va después de Session (o Routing) y antes de Authorization.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();