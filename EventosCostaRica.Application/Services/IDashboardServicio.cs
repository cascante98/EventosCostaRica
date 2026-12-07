using EventosCostaRica.Application.Dtos;

namespace EventosCostaRica.Application.Services
{
    public interface IDashboardServicio
    {
        /// <summary>Estadisticas del panel del Administrador.</summary>
        Task<DashboardDto> ObtenerAsync(CancellationToken cancellationToken = default);
    }
}
