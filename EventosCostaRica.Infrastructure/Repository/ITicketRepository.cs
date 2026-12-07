using EventosCostaRica.Domain;

namespace EventosCostaRica.Infrastructure.Repository;

public interface ITicketRepository : IRepository<Ticket>
{
    /// <summary>Asientos ya vendidos de un evento (fila, numero).</summary>
    Task<HashSet<(int Fila, int Numero)>> ObtenerAsientosOcupadosAsync(int idEvento, CancellationToken cancellationToken = default);

    /// <summary>Indica si el usuario compro al menos una entrada del evento.</summary>
    Task<bool> UsuarioTieneTicketAsync(int idUsuario, int idEvento, CancellationToken cancellationToken = default);
}
