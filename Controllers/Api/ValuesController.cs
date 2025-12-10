using Gestion2.Data;
using Gestion2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gestion2.Controllers.Api
{
    // Define esta clase como un controlador API
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: api/Auth/Login
        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO loginDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // 1. Buscar el usuario por NumEmpleado (simulando que es el username)
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.NumEmpleado == loginDto.NumEmpleado);

            if (usuario == null)
            {
                // Usuario no encontrado o contraseña incorrecta
                return Unauthorized(new { message = "Credenciales inválidas." });
            }

            // 2. SIMULACIÓN DE VERIFICACIÓN DE CONTRASEÑA
            // NOTA: En un proyecto real, usarías bcrypt o PBKDF2.
            // Aquí, simularemos la encriptación verificando si el hash coincide.
            // Para el ejemplo, asumiremos que la contraseña es el mismo NumEmpleado
            // y que el 'PasswordHash' también es NumEmpleado.
            bool passwordEsValida = (loginDto.Password == usuario.PasswordHash);

            if (!passwordEsValida)
            {
                return Unauthorized(new { message = "Credenciales inválidas." });
            }

            // 3. Autenticación Exitosa: Creación de Token o Ticket
            // Para mantenerlo simple con tu arquitectura, devolveremos los datos del usuario.

            // En un caso real con JWT, se generaría el token aquí.

            // Devolvemos la información esencial del usuario al cliente MVC
            return Ok(new
            {
                NumEmpleado = usuario.NumEmpleado,
                NombreCompleto = usuario.NombreCompleto,
                Rol = usuario.Rol,
                Token = "SIMULATED_TOKEN_XYZ123" // Simulación de un token
            });
        }
    }
}