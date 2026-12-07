using System.ComponentModel.DataAnnotations;

namespace EventosCostaRica.Application.Dtos
{
    public class ResenaDto
    {
        public int Id { get; set; }

        public int IdEvento { get; set; }

        public string NombreEvento { get; set; } = string.Empty;

        public string NombreUsuario { get; set; } = string.Empty;

        public int Calificacion { get; set; }

        public string Comentario { get; set; } = string.Empty;

        public string Estado { get; set; } = string.Empty;

        public DateTime Fecha { get; set; }
    }

    public class CrearResenaDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Evento no válido")]
        public int IdEvento { get; set; }

        [Range(1, 5, ErrorMessage = "La calificación debe estar entre 1 y 5 estrellas")]
        [Display(Name = "Calificación")]
        public int Calificacion { get; set; }

        [Required(ErrorMessage = "Escriba un comentario")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "El comentario debe tener entre 5 y 1000 caracteres")]
        public string Comentario { get; set; } = string.Empty;
    }

    // Peticion PUT /api/resenas/{id}/moderar
    public class ModerarResenaDto
    {
        public bool Aprobar { get; set; }
    }

    // Indica si el usuario puede escribir una resenna de un evento y, si no, por que
    public class PermisoResenaDto
    {
        public bool Permitido { get; set; }

        public string Motivo { get; set; } = string.Empty;
    }
}
