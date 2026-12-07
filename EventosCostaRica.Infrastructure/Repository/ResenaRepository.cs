using Microsoft.EntityFrameworkCore;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Data;

namespace EventosCostaRica.Infrastructure.Repository;

public class ResenaRepository : Repository<Resena>, IResenaRepository
{
    public ResenaRepository(ApplicationDbContext context) : base(context)
    {
    }

    protected override IQueryable<Resena> Consulta()
    {
        return base.Consulta()
            .Include(r => r.FkUsuarioNavigation)
            .Include(r => r.FkEventoNavigation);
    }

    public async Task<List<Resena>> ObtenerAprobadasPorEventoAsync(int idEvento, CancellationToken cancellationToken = default)
    {
        return await Consulta()
            .Where(r => r.FkEvento == idEvento && r.Estado == EstadoResena.Aprobada)
            .OrderByDescending(r => r.Fecha)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Resena>> ObtenerPorEstadoAsync(string? estado, CancellationToken cancellationToken = default)
    {
        var consulta = Consulta();

        if (!string.IsNullOrWhiteSpace(estado))
        {
            consulta = consulta.Where(r => r.Estado == estado);
        }

        return await consulta.OrderBy(r => r.Fecha).ToListAsync(cancellationToken);
    }

    public async Task<bool> ExisteAsync(int idUsuario, int idEvento, CancellationToken cancellationToken = default)
    {
        return await _dbSet.AnyAsync(r => r.FkUsuario == idUsuario && r.FkEvento == idEvento, cancellationToken);
    }
}
