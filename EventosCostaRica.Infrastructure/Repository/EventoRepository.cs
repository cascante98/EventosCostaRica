using Microsoft.EntityFrameworkCore;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Data;

namespace EventosCostaRica.Infrastructure.Repository;

public class EventoRepository : Repository<Evento>, IEventoRepository
{
    public EventoRepository(ApplicationDbContext context) : base(context)
    {
    }

    protected override IQueryable<Evento> Consulta()
    {
        return base.Consulta().OrderBy(e => e.FechaEvento);
    }

    public async Task<List<Evento>> ObtenerCarteleraAsync(DateTime desde, string? categoria, CancellationToken cancellationToken = default)
    {
        var consulta = Consulta().Where(e => e.Activo && e.FechaEvento > desde);

        if (!string.IsNullOrWhiteSpace(categoria))
        {
            consulta = consulta.Where(e => e.Categoria == categoria);
        }

        return await consulta.ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<int, List<int>>> ObtenerIdsImagenesAsync(IEnumerable<int> idsEventos, CancellationToken cancellationToken = default)
    {
        var ids = idsEventos.ToList();

        // Proyeccion: solo se leen los ids, nunca el contenido binario
        var imagenes = await _context.ImagenesEvento
            .AsNoTracking()
            .Where(i => ids.Contains(i.FkEvento))
            .OrderBy(i => i.Orden)
            .Select(i => new { i.FkEvento, i.Id })
            .ToListAsync(cancellationToken);

        return imagenes
            .GroupBy(i => i.FkEvento)
            .ToDictionary(g => g.Key, g => g.Select(i => i.Id).ToList());
    }

    public async Task<ImagenEvento?> ObtenerImagenAsync(int idImagen, CancellationToken cancellationToken = default)
    {
        return await _context.ImagenesEvento
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == idImagen, cancellationToken);
    }

    public async Task ReemplazarImagenesAsync(int idEvento, List<ImagenEvento> imagenes, CancellationToken cancellationToken = default)
    {
        await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);

        await _context.ImagenesEvento.Where(i => i.FkEvento == idEvento).ExecuteDeleteAsync(cancellationToken);

        foreach (var imagen in imagenes)
        {
            imagen.FkEvento = idEvento;
        }

        await _context.ImagenesEvento.AddRangeAsync(imagenes, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
    }

    public async Task<bool> TieneVentasAsync(int idEvento, CancellationToken cancellationToken = default)
    {
        return await _context.Tickets.AnyAsync(t => t.FkEvento == idEvento, cancellationToken);
    }

    public async Task<int> ContarVendidasAsync(int idEvento, CancellationToken cancellationToken = default)
    {
        return await _context.Tickets.CountAsync(t => t.FkEvento == idEvento, cancellationToken);
    }

    public async Task<int> ObtenerSiguienteConsecutivoAsync(CancellationToken cancellationToken = default)
    {
        var maximo = await _context.Eventos.MaxAsync(e => (int?)e.Id, cancellationToken) ?? 0;
        return maximo + 1;
    }
}
