namespace EventosCostaRica.Application.Dtos
{
    public class AsientoDto
    {
        public int Fila { get; set; }

        public int Numero { get; set; }

        public string Codigo { get; set; } = string.Empty;

        // Vendido a otra persona (no se puede elegir)
        public bool Ocupado { get; set; }

        // Ya esta en el carrito del usuario actual
        public bool EnCarrito { get; set; }
    }

    // Mapa de asientos de un evento para la pantalla de seleccion
    public class MapaAsientosDto
    {
        public EventoDto Evento { get; set; } = null!;

        public List<List<AsientoDto>> Filas { get; set; } = new();
    }
}
