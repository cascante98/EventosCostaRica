namespace EventosCostaRica.Application.Dtos
{
    public class EventoBajoAforoDto
    {
        public int Id { get; set; }

        public string Codigo { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public DateTime FechaEvento { get; set; }

        public int EntradasDisponibles { get; set; }

        public int Aforo { get; set; }

        public int PorcentajeDisponible => Aforo == 0 ? 0 : EntradasDisponibles * 100 / Aforo;
    }

    public class VentaDiaDto
    {
        public string Dia { get; set; } = string.Empty;

        public int Entradas { get; set; }

        public decimal Ingresos { get; set; }
    }

    public class IngresoEventoDto
    {
        public string Evento { get; set; } = string.Empty;

        public int Entradas { get; set; }

        public decimal Ingresos { get; set; }
    }

    // Respuesta de GET /api/dashboard
    public class DashboardDto
    {
        public int UsuariosActivos { get; set; }

        public int UsuariosInactivos { get; set; }

        public int TotalUsuarios => UsuariosActivos + UsuariosInactivos;

        public int EventosEnCartelera { get; set; }

        public int EventosProximos { get; set; }

        public List<EventoBajoAforoDto> EventosBajoAforo { get; set; } = new();

        public List<VentaDiaDto> VentasUltimaSemana { get; set; } = new();

        public List<IngresoEventoDto> IngresosPorEvento { get; set; } = new();
    }
}
