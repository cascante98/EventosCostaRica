using EventosCostaRica.Application.Dtos;

namespace EventosCostaRica.Application.Services
{
    public interface IOrdenServicio
    {
        /// <summary>Historial de compras del usuario con sus tickets.</summary>
        Task<List<OrdenDto>> ObtenerHistorialAsync(int idUsuario, CancellationToken cancellationToken = default);
    }
}
