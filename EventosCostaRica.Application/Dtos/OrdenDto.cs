namespace EventosCostaRica.Application.Dtos
{
    public class TicketDto
    {
        public Guid Codigo { get; set; }

        public string Asiento { get; set; } = string.Empty;
    }

    public class DetalleOrdenDto
    {
        public int IdEvento { get; set; }

        public string NombreEvento { get; set; } = string.Empty;

        public string Lugar { get; set; } = string.Empty;

        public DateTime FechaEvento { get; set; }

        public int Cantidad { get; set; }

        public decimal PrecioUnitario { get; set; }

        public decimal Subtotal { get; set; }

        public bool EventoRealizado => FechaEvento <= DateTime.Now;

        public List<TicketDto> Tickets { get; set; } = new();
    }

    public class OrdenDto
    {
        public int Id { get; set; }

        public DateTime FechaOrden { get; set; }

        public decimal Total { get; set; }

        public List<DetalleOrdenDto> Detalles { get; set; } = new();

        public int CantidadEntradas => Detalles.Sum(d => d.Cantidad);
    }
}
