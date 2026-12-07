using Microsoft.EntityFrameworkCore;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Data;

namespace EventosCostaRica.Infrastructure.Repository;

public class DashboardRepository : IDashboardRepository
{
    private const int CantidadEventosGrafico = 8;
    private const int DiasVentas = 7;

    private readonly ApplicationDbContext _context;

    public DashboardRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<EstadisticasDashboard> ObtenerEstadisticasAsync(DateTime ahora, CancellationToken cancellationToken = default)
    {
        var usuariosActivos = await _context.Users.CountAsync(u => u.Activo, cancellationToken);
        var usuariosInactivos = await _context.Users.CountAsync(u => !u.Activo, cancellationToken);

        var eventosEnCartelera = await _context.Eventos.CountAsync(e => e.Activo, cancellationToken);
        var eventosProximos = await _context.Eventos.CountAsync(e => e.Activo && e.FechaEvento > ahora, cancellationToken);

        // Bajo aforo: le queda el 20% o menos de las entradas (misma regla que Evento.TieneBajoAforo)
        var bajoAforo = await _context.Eventos
            .AsNoTracking()
            .Where(e => e.Activo
                && e.FechaEvento > ahora
                && e.EntradasDisponibles > 0
                && e.EntradasDisponibles * 100 <= e.Filas * e.AsientosPorFila * Evento.PorcentajeBajoAforo)
            .OrderBy(e => e.EntradasDisponibles)
            .ToListAsync(cancellationToken);

        // Entradas vendidas e ingresos de los ultimos 7 dias, agrupados por dia
        var desde = ahora.Date.AddDays(-(DiasVentas - 1));
        var ventasAgrupadas = await _context.DetallesOrden
            .AsNoTracking()
            .Where(d => d.FkOrdenNavigation.FechaOrden >= desde)
            .GroupBy(d => d.FkOrdenNavigation.FechaOrden.Date)
            .Select(g => new { Dia = g.Key, Entradas = g.Sum(d => d.Cantidad), Ingresos = g.Sum(d => d.Subtotal) })
            .ToListAsync(cancellationToken);

        // Se completan los dias sin ventas con 0 para que el grafico siempre tenga 7 puntos
        var ventasSemana = Enumerable.Range(0, DiasVentas)
            .Select(i => desde.AddDays(i))
            .Select(dia =>
            {
                var venta = ventasAgrupadas.FirstOrDefault(v => v.Dia == dia);
                return new VentaDiaria(dia, venta?.Entradas ?? 0, venta?.Ingresos ?? 0);
            })
            .ToList();

        var ingresosAgrupados = await _context.DetallesOrden
            .AsNoTracking()
            .GroupBy(d => d.FkEventoNavigation.Nombre)
            .Select(g => new { Evento = g.Key, Entradas = g.Sum(d => d.Cantidad), Ingresos = g.Sum(d => d.Subtotal) })
            .OrderByDescending(i => i.Ingresos)
            .Take(CantidadEventosGrafico)
            .ToListAsync(cancellationToken);

        var ingresosPorEvento = ingresosAgrupados
            .Select(i => new IngresoEvento(i.Evento, i.Entradas, i.Ingresos))
            .ToList();

        return new EstadisticasDashboard(
            usuariosActivos, usuariosInactivos, eventosEnCartelera, eventosProximos,
            bajoAforo, ventasSemana, ingresosPorEvento);
    }
}
