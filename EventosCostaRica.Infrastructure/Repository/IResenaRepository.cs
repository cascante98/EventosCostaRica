using EventosCostaRica.Domain;

namespace EventosCostaRica.Infrastructure.Repository;

public interface IResenaRepository : IRepository<Resena>
{
    /// <summary>Resennas aprobadas de un evento (visibles al publico).</summary>
    Task<List<Resena>> ObtenerAprobadasPorEventoAsync(int idEvento, CancellationToken cancellationToken = default);

    /// <summary>Resennas para moderar, filtradas por estado (null = todas).</summary>
    Task<List<Resena>> ObtenerPorEstadoAsync(string? estado, CancellationToken cancellationToken = default);

    Task<bool> ExisteAsync(int idUsuario, int idEvento, CancellationToken cancellationToken = default);
}
