using System.ComponentModel.DataAnnotations;

namespace EventosCostaRica.Application.Dtos
{
    public class EventoDto
    {
        public int Id { get; set; }

        // Lo genera el sistema (EVT-0001); solo lectura
        [Display(Name = "Código")]
        public string? Codigo { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(150, ErrorMessage = "Máximo 150 caracteres")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "La descripción es obligatoria")]
        [StringLength(1000, ErrorMessage = "Máximo 1000 caracteres")]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;

        [Required(ErrorMessage = "La categoría es obligatoria")]
        [Display(Name = "Categoría")]
        public string Categoria { get; set; } = string.Empty;

        [Required(ErrorMessage = "El lugar es obligatorio")]
        [StringLength(150, ErrorMessage = "Máximo 150 caracteres")]
        [Display(Name = "Lugar / recinto")]
        public string Lugar { get; set; } = string.Empty;

        [Required(ErrorMessage = "La fecha es obligatoria")]
        [Display(Name = "Fecha y hora")]
        public DateTime FechaEvento { get; set; } = DateTime.Today.AddDays(7).AddHours(19);

        [Range(0, 10_000_000, ErrorMessage = "El precio debe estar entre 0 y 10.000.000")]
        [Display(Name = "Precio (₡)")]
        public decimal Precio { get; set; }

        [Range(1, Domain.Evento.MaximoFilas, ErrorMessage = "Entre 1 y 26 filas")]
        public int Filas { get; set; } = Domain.Evento.FilasPorDefecto;

        [Range(1, Domain.Evento.MaximoAsientosPorFila, ErrorMessage = "Entre 1 y 30 asientos por fila")]
        [Display(Name = "Asientos por fila")]
        public int AsientosPorFila { get; set; } = Domain.Evento.AsientosPorFilaPorDefecto;

        public bool Activo { get; set; } = true;

        // ----- Calculados (solo lectura) -----
        public int Aforo { get; set; }

        public int EntradasDisponibles { get; set; }

        public int EntradasVendidas { get; set; }

        public bool EstaAgotado { get; set; }

        public bool BajoAforo { get; set; }

        public bool YaOcurrio { get; set; }

        public List<int> ImagenesIds { get; set; } = new();
    }

    // Archivo de imagen recibido en un formulario (la capa web convierte IFormFile en este DTO)
    public class ImagenSubidaDto
    {
        public string NombreArchivo { get; set; } = string.Empty;

        public string TipoContenido { get; set; } = string.Empty;

        public byte[] Contenido { get; set; } = [];
    }

    // Imagen lista para devolverse como archivo
    public class ImagenDto
    {
        public string NombreArchivo { get; set; } = string.Empty;

        public string TipoContenido { get; set; } = string.Empty;

        public byte[] Contenido { get; set; } = [];
    }

    public class CambiarEstadoDto
    {
        public bool Activo { get; set; }
    }
}
