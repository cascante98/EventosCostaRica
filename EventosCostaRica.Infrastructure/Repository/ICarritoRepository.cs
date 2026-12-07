using EventosCostaRica.Domain;

namespace EventosCostaRica.Infrastructure.Repository;

public interface ICarritoRepository : IRepository<CarritoItem>
{
    /// <summary>Items del carrito del usuario con su evento.</summary>
    Task<List<CarritoItem>> ObtenerPorUsuarioAsync(int idUsuario, CancellationToken cancellationToken = default);

    /// <summary>Asientos que el usuario ya tiene en el carrito para un evento.</summary>
    Task<HashSet<(int Fila, int Numero)>> ObtenerAsientosEnCarritoAsync(int idUsuario, int idEvento, CancellationToken cancellationToken = default);

    Task<bool> AgregarVariosAsync(List<CarritoItem> items, CancellationToken cancellationToken = default);

    /// <summary>Elimina un item solo si pertenece al usuario.</summary>
    Task<bool> EliminarItemAsync(int idUsuario, int idItem, CancellationToken cancellationToken = default);

    Task<int> VaciarAsync(int idUsuario, CancellationToken cancellationToken = default);
}
