using Microsoft.EntityFrameworkCore;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Data;

namespace EventosCostaRica.Infrastructure.Repository;

public class OrdenRepository : Repository<Orden>, IOrdenRepository
{
    public OrdenRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ResultadoConfirmacion> ConfirmarCompraAsync(Orden orden, DateTime ahora, CancellationToken cancellationToken = default)
    {
        await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Los eventos se procesan siempre en el mismo orden (por Id) para evitar bloqueos mutuos (deadlocks)
            foreach (var detalle in orden.Detalles.OrderBy(d => d.FkEvento))
            {
                var cantidad = detalle.Tickets.Count;

                // UPDATE atomico: solo descuenta si todavia hay cupo suficiente. SQL Server bloquea la fila del evento
                // hasta el COMMIT, asi que una segunda compra simultanea espera y luego ve el cupo ya descontado
                var filasAfectadas = await _context.Eventos
                    .Where(e => e.Id == detalle.FkEvento
                        && e.Activo
                        && e.FechaEvento > ahora
                        && e.EntradasDisponibles >= cantidad)
                    .ExecuteUpdateAsync(s => s.SetProperty(e => e.EntradasDisponibles, e => e.EntradasDisponibles - cantidad), cancellationToken);

                if (filasAfectadas == 0)
                {
                    await transaccion.RollbackAsync(cancellationToken);
                    return ResultadoConfirmacion.SinCupo(detalle.FkEvento);
                }
            }

            // Orden + detalles + tickets en un solo SaveChanges. El indice unico (Evento, Fila, Numero)
            // rechaza un asiento que otro asociado acaba de comprar
            await _dbSet.AddAsync(orden, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            await _context.CarritoItems
                .Where(c => c.FkUsuario == orden.FkUsuario)
                .ExecuteDeleteAsync(cancellationToken);

            await transaccion.CommitAsync(cancellationToken);
            return ResultadoConfirmacion.Correcto(orden.Id);
        }
        catch (DbUpdateException)
        {
            await transaccion.RollbackAsync(cancellationToken);
            _context.ChangeTracker.Clear();
            return ResultadoConfirmacion.Duplicado();
        }
    }

    public async Task<List<Orden>> ObtenerPorUsuarioAsync(int idUsuario, CancellationToken cancellationToken = default)
    {
        return await Consulta()
            .Include(o => o.Detalles)
                .ThenInclude(d => d.FkEventoNavigation)
            .Include(o => o.Detalles)
                .ThenInclude(d => d.Tickets)
            .Where(o => o.FkUsuario == idUsuario)
            .OrderByDescending(o => o.FechaOrden)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }
}
