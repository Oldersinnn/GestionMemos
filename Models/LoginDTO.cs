using System.ComponentModel.DataAnnotations;

namespace Gestion2.Models
{
    // DTO para manejar la entrada del login
    public class LoginDTO
    {
        [Required]
        public string NumEmpleado { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }
}