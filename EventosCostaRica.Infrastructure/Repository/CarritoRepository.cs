using Microsoft.EntityFrameworkCore;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Data;

namespace EventosCostaRica.Infrastructure.Repository;

public class CarritoRepository : Repository<CarritoItem>, ICarritoRepository
{
    public CarritoRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<List<CarritoItem>> ObtenerPorUsuarioAsync(int idUsuario, CancellationToken cancellationToken = default)
    {
        return await Consulta()
            .Include(c => c.FkEventoNavigation)
            .Where(c => c.FkUsuario == idUsuario)
            .OrderBy(c => c.FkEventoNavigation.FechaEvento)
            .ThenBy(c => c.Fila)
            .ThenBy(c => c.Numero)
            .ToListAsync(cancellationToken);
    }

    public async Task<HashSet<(int Fila, int Numero)>> ObtenerAsientosEnCarritoAsync(int idUsuario, int idEvento, CancellationToken cancellationToken = default)
    {
        var asientos = await Consulta()
            .Where(c => c.FkUsuario == idUsuario && c.FkEvento == idEvento)
            .Select(c => new { c.Fila, c.Numero })
            .ToListAsync(cancellationToken);

        return asientos.Select(a => (a.Fila, a.Numero)).ToHashSet();
    }

    public async Task<bool> AgregarVariosAsync(List<CarritoItem> items, CancellationToken cancellationToken = default)
    {
        try
        {
            await _dbSet.AddRangeAsync(items, cancellationToken);
            return await _context.SaveChangesAsync(cancellationToken) == items.Count;
        }
        catch (DbUpdateException)
        {
            // Indice unico: el asiento ya estaba en el carrito (doble clic, dos pestannas...)
            _context.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<bool> EliminarItemAsync(int idUsuario, int idItem, CancellationToken cancellationToken = default)
    {
        var eliminados = await _dbSet
            .Where(c => c.Id == idItem && c.FkUsuario == idUsuario)
            .ExecuteDeleteAsync(cancellationToken);

        return eliminados > 0;
    }

    public async Task<int> VaciarAsync(int idUsuario, CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(c => c.FkUsuario == idUsuario).ExecuteDeleteAsync(cancellationToken);
    }
}
