using EventosCostaRica.Domain;

namespace EventosCostaRica.Infrastructure.Repository;

public interface IOrdenRepository : IRepository<Orden>
{
    /// <summary>
    /// Confirma la compra en UNA transaccion: valida y decrementa el aforo de cada evento,
    /// guarda la orden con sus detalles y tickets, y vacia el carrito. Si algo falla se revierte todo.
    /// </summary>
    /// <param name="orden">Orden armada con sus detalles y tickets.</param>
    /// <param name="ahora">Fecha actual (solo se venden eventos futuros).</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    Task<ResultadoConfirmacion> ConfirmarCompraAsync(Orden orden, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Historial de ordenes del usuario con sus detalles, eventos y tickets.</summary>
    Task<List<Orden>> ObtenerPorUsuarioAsync(int idUsuario, CancellationToken cancellationToken = default);
}
