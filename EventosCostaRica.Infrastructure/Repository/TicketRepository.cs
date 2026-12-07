using Microsoft.EntityFrameworkCore;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Data;

namespace EventosCostaRica.Infrastructure.Repository;

public class TicketRepository : Repository<Ticket>, ITicketRepository
{
    public TicketRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<HashSet<(int Fila, int Numero)>> ObtenerAsientosOcupadosAsync(int idEvento, CancellationToken cancellationToken = default)
    {
        var asientos = await Consulta()
            .Where(t => t.FkEvento == idEvento)
            .Select(t => new { t.Fila, t.Numero })
            .ToListAsync(cancellationToken);

        return asientos.Select(a => (a.Fila, a.Numero)).ToHashSet();
    }

    public async Task<bool> UsuarioTieneTicketAsync(int idUsuario, int idEvento, CancellationToken cancellationToken = default)
    {
        return await Consulta()
            .AnyAsync(t => t.FkEvento == idEvento && t.FkDetalleOrdenNavigation.FkOrdenNavigation.FkUsuario == idUsuario, cancellationToken);
    }
}
