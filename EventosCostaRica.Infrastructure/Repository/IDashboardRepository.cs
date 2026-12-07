namespace EventosCostaRica.Infrastructure.Repository;

public interface IDashboardRepository
{
    /// <summary>
    /// Calcula las estadisticas del panel del Administrador con consultas agregadas en SQL Server.
    /// </summary>
    Task<EstadisticasDashboard> ObtenerEstadisticasAsync(DateTime ahora, CancellationToken cancellationToken = default);
}
