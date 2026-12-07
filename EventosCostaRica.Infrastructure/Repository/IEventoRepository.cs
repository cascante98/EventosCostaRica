using EventosCostaRica.Domain;

namespace EventosCostaRica.Infrastructure.Repository;

public interface IEventoRepository : IRepository<Evento>
{
    /// <summary>Eventos activos y futuros (cartelera publica), opcionalmente filtrados por categoria.</summary>
    Task<List<Evento>> ObtenerCarteleraAsync(DateTime desde, string? categoria, CancellationToken cancellationToken = default);

    /// <summary>Ids de las imagenes de cada evento, en orden (sin cargar el contenido binario).</summary>
    Task<Dictionary<int, List<int>>> ObtenerIdsImagenesAsync(IEnumerable<int> idsEventos, CancellationToken cancellationToken = default);

    /// <summary>Imagen con su contenido binario, para mostrarla.</summary>
    Task<ImagenEvento?> ObtenerImagenAsync(int idImagen, CancellationToken cancellationToken = default);

    /// <summary>Reemplaza todas las imagenes del evento por las nuevas (en una transaccion).</summary>
    Task ReemplazarImagenesAsync(int idEvento, List<ImagenEvento> imagenes, CancellationToken cancellationToken = default);

    Task<bool> TieneVentasAsync(int idEvento, CancellationToken cancellationToken = default);

    Task<int> ContarVendidasAsync(int idEvento, CancellationToken cancellationToken = default);

    Task<int> ObtenerSiguienteConsecutivoAsync(CancellationToken cancellationToken = default);
}
