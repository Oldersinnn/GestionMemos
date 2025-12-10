using Gestion2.Data;
using Gestion2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace Gestion2.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        // =========================================================================
        // 1. AUTENTICACIÓN Y SESIÓN
        // =========================================================================

        // GET: Muestra el formulario de login
        public IActionResult Login()
        {
            // Si el usuario ya está autenticado, redirigir a Index
            if (HttpContext.Session.GetString("NumEmpleado") != null)
            {
                return RedirectToAction("Index");
            }
            return View();
        }

        // POST: Envía credenciales a la API y maneja la respuesta
        [HttpPost]
        public async Task<IActionResult> Login(LoginDTO loginDto)
        {
            if (!ModelState.IsValid)
            {
                // Devolver el formulario con errores si el DTO no es válido
                return View(loginDto);
            }

            using (var client = new HttpClient())
            {
                // Construir la URL de la API de autenticación
                var apiUrl = $"{Request.Scheme}://{Request.Host}/api/Auth/Login";

                // Serializar el DTO a JSON
                var jsonContent = JsonSerializer.Serialize(loginDto);
                var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                // Llamar a la API
                var response = await client.PostAsync(apiUrl, httpContent);

                if (response.IsSuccessStatusCode)
                {
                    // Leer la respuesta de la API y deserializar
                    var responseContent = await response.Content.ReadAsStringAsync();

                    // Nota: Usamos JsonDocument para manejar la respuesta dinámica
                    using var doc = JsonDocument.Parse(responseContent);
                    var userData = doc.RootElement;

                    // --- INICIO DE LA LÓGICA DE AUTENTICACIÓN (COOKIES/CLAIMS) ---

                    // 1. Almacenar datos en la sesión (MANTENER para Nombre y Rol)
                    HttpContext.Session.SetString("NumEmpleado", userData.GetProperty("numEmpleado").GetString() ?? "");
                    HttpContext.Session.SetString("NombreCompleto", userData.GetProperty("nombreCompleto").GetString() ?? "Usuario");
                    HttpContext.Session.SetString("Rol", userData.GetProperty("rol").GetString() ?? "Registrador");

                    // 2. Crear los Claims (Identidad del Usuario)
                    var claims = new List<Claim>
            {
                // ClaimTypes.NameIdentifier (ID único) es crucial
                new Claim(ClaimTypes.NameIdentifier, userData.GetProperty("numEmpleado").GetString() ?? ""),
                new Claim(ClaimTypes.Name, userData.GetProperty("nombreCompleto").GetString() ?? "Usuario"),
                new Claim(ClaimTypes.Role, userData.GetProperty("rol").GetString() ?? "Registrador"),
            };

                    var claimsIdentity = new ClaimsIdentity(
                        claims, CookieAuthenticationDefaults.AuthenticationScheme);

                    var authProperties = new AuthenticationProperties
                    {
                        // Configuración de la cookie de autenticación
                        IsPersistent = true, // Si quieres que la sesión se mantenga después de cerrar el navegador
                        IssuedUtc = DateTimeOffset.UtcNow,
                        ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30) // Expiración después de 30 minutos
                    };

                    // 3. Firmar y emitir el ticket de autenticación (Crea la cookie)
                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(claimsIdentity),
                        authProperties);

                    // --- FIN DE LA LÓGICA DE AUTENTICACIÓN ---

                    return RedirectToAction("Index");
                }
                else
                {
                    // Manejar error de autenticación (401 Unauthorized)
                    ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos.");
                    return View(loginDto);
                }
            }
        }

        // Acción para cerrar sesión
        [ResponseCache(NoStore = true, Duration = 0, Location = ResponseCacheLocation.None)]
        public IActionResult Logout()
        {
            // 1. Desautenticar el ticket (Borra la cookie de autenticación)
            HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // 2. Limpiar variables de sesión (Nombre, Rol, etc.)
            HttpContext.Session.Clear();

            // 3. Redirigir a Login
            return RedirectToAction("Login");
        }


        // =========================================================================
        // 2. ACCIONES PROTEGIDAS Y REDIRECCIONAMIENTOS
        // =========================================================================

        public IActionResult Index()
        {
            // Protección: Si no está autenticado, redirigir a Login
            if (HttpContext.Session.GetString("NumEmpleado") == null)
            {
                return RedirectToAction("Login");
            }

            // Pasar el nombre del usuario a la vista
            ViewBag.Usuario = HttpContext.Session.GetString("NombreCompleto") ?? "Usuario";
            return View();
        }

        public IActionResult Privacy()
        {
            // Protección
            if (HttpContext.Session.GetString("NumEmpleado") == null)
            {
                return RedirectToAction("Login");
            }
            return View();
        }

        // Redirecciona a la consulta general con filtro de activos
        public IActionResult Consultas()
        {
            // Protección
            if (HttpContext.Session.GetString("NumEmpleado") == null)
            {
                return RedirectToAction("Login");
            }
            // Redirección a RegistroController/Index
            return RedirectToAction("Index", "Registro", new { estatusFiltro = "Activo" });
        }

        // Redirecciona a la consulta general con filtro de cancelados
        public IActionResult Cancelar()
        {
            // Protección
            if (HttpContext.Session.GetString("NumEmpleado") == null)
            {
                return RedirectToAction("Login");
            }
            // Redirección a RegistroController/Index
            return RedirectToAction("Index", "Registro", new { estatusFiltro = "Cancelado" });
        }

        // Acción para mostrar el formulario de creación (Protegido)
        public IActionResult Create()
        {
            // Protección
            if (HttpContext.Session.GetString("NumEmpleado") == null)
            {
                return RedirectToAction("Login");
            }
            return View();
        }

        // Acción para recibir los datos del formulario de creación (POST) (Protegido)
        [HttpPost]
        public IActionResult Create(MemoModel memo)
        {
            // Protección
            if (HttpContext.Session.GetString("NumEmpleado") == null)
            {
                return RedirectToAction("Login");
            }

            // ... (Tu lógica de asignación de Folio, Año, Estatus, UsuarioRegistro) ...
            var ultimo = _context.Memos
              .Where(x => x.Año == DateTime.Now.Year)
              .OrderByDescending(x => x.Folio)
              .FirstOrDefault();

            memo.Folio = ultimo == null ? 1 : ultimo.Folio + 1;
            memo.Año = DateTime.Now.Year;
            memo.FechaRegistro = DateTime.Now;
            memo.Estatus = "Activo";

            memo.UsuarioRegistro = HttpContext.Session.GetString("NumEmpleado") ?? "Sistema";

            _context.Memos.Add(memo);
            _context.SaveChanges();

            return RedirectToAction("Details", new { id = memo.Id });
        }

        public IActionResult Details(int id)
        {
            // Protección
            if (HttpContext.Session.GetString("NumEmpleado") == null)
            {
                return RedirectToAction("Login");
            }
            // ... (Tu lógica de Details) ...
            var memo = _context.Memos
                .Include(m => m.Cancelaciones)
                .FirstOrDefault(m => m.Id == id);

            if (memo == null)
                return NotFound();

            return View(memo);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}