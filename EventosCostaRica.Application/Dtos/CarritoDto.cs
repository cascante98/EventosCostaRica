using System.ComponentModel.DataAnnotations;

namespace EventosCostaRica.Application.Dtos
{
    // Peticion POST /api/carrito: asientos de un evento a agregar
    public class AgregarCarritoDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Evento no válido")]
        public int IdEvento { get; set; }

        [MinLength(1, ErrorMessage = "Debe seleccionar al menos un asiento")]
        public List<string> Asientos { get; set; } = new();
    }

    public class CarritoItemDto
    {
        public int Id { get; set; }

        public string Asiento { get; set; } = string.Empty;

        // El asiento fue vendido a otra persona despues de agregarlo al carrito
        public bool YaVendido { get; set; }
    }

    // Items del carrito agrupados por evento
    public class CarritoEventoDto
    {
        public int IdEvento { get; set; }

        public string CodigoEvento { get; set; } = string.Empty;

        public string NombreEvento { get; set; } = string.Empty;

        public string Lugar { get; set; } = string.Empty;

        public DateTime FechaEvento { get; set; }

        public decimal PrecioUnitario { get; set; }

        public int EntradasDisponibles { get; set; }

        // false si el evento ya no se puede comprar (inactivo, pasado, sin cupo suficiente)
        public bool Disponible { get; set; }

        public string? Aviso { get; set; }

        public List<CarritoItemDto> Items { get; set; } = new();

        public decimal Subtotal => PrecioUnitario * Items.Count;
    }

    public class CarritoDto
    {
        public List<CarritoEventoDto> Eventos { get; set; } = new();

        public int CantidadEntradas => Eventos.Sum(e => e.Items.Count);

        public decimal Total => Eventos.Sum(e => e.Subtotal);

        public bool PuedeConfirmarse => Eventos.Count > 0 && Eventos.All(e => e.Disponible && e.Items.All(i => !i.YaVendido));
    }
}
