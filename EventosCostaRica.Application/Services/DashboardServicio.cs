using System.Globalization;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.Application.Services
{
    public class DashboardServicio : IDashboardServicio
    {
        private static readonly CultureInfo Cultura = new("es-CR");

        private readonly IDashboardRepository _dashboardRepository;
        private readonly IReloj _reloj;

        public DashboardServicio(IDashboardRepository dashboardRepository, IReloj reloj)
        {
            _dashboardRepository = dashboardRepository;
            _reloj = reloj;
        }

        public async Task<DashboardDto> ObtenerAsync(CancellationToken cancellationToken = default)
        {
            var datos = await _dashboardRepository.ObtenerEstadisticasAsync(_reloj.Ahora, cancellationToken);

            return new DashboardDto
            {
                UsuariosActivos = datos.UsuariosActivos,
                UsuariosInactivos = datos.UsuariosInactivos,
                EventosEnCartelera = datos.EventosEnCartelera,
                EventosProximos = datos.EventosProximos,
                EventosBajoAforo = datos.EventosBajoAforo.Select(e => new EventoBajoAforoDto
                {
                    Id = e.Id,
                    Codigo = e.Codigo,
                    Nombre = e.Nombre,
                    FechaEvento = e.FechaEvento,
                    EntradasDisponibles = e.EntradasDisponibles,
                    Aforo = e.Aforo()
                }).ToList(),
                VentasUltimaSemana = datos.VentasUltimaSemana.Select(v => new VentaDiaDto
                {
                    Dia = v.Dia.ToString("ddd dd/MM", Cultura),
                    Entradas = v.Entradas,
                    Ingresos = v.Ingresos
                }).ToList(),
                IngresosPorEvento = datos.IngresosPorEvento.Select(i => new IngresoEventoDto
                {
                    Evento = i.Evento,
                    Entradas = i.Entradas,
                    Ingresos = i.Ingresos
                }).ToList()
            };
        }
    }
}
