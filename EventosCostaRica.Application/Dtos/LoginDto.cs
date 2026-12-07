using System.ComponentModel.DataAnnotations;

namespace EventosCostaRica.Application.Dtos
{
    public class LoginDto
    {
        [Required(ErrorMessage = "Ingrese su usuario")]
        [Display(Name = "Usuario")]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese su contraseña")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Contrasenna { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }
}
