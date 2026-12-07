using EventosCostaRica.Application.Dtos;

namespace EventosCostaRica.Application.Services
{
    public interface IResenaServicio
    {
        /// <summary>Resennas aprobadas de un evento (publicas).</summary>
        Task<List<ResenaDto>> ObtenerAprobadasAsync(int idEvento, CancellationToken cancellationToken = default);

        /// <summary>Resennas para el panel de moderacion (null = todas).</summary>
        Task<List<ResenaDto>> ObtenerParaModerarAsync(string? estado, CancellationToken cancellationToken = default);

        /// <summary>Indica si el usuario puede escribir una resenna del evento.</summary>
        Task<PermisoResenaDto> VerificarPermisoAsync(int idUsuario, int idEvento, CancellationToken cancellationToken = default);

        /// <summary>Registra una resenna en estado Pendiente.</summary>
        Task<Respuesta<ResenaDto>> CrearAsync(int idUsuario, CrearResenaDto resena, CancellationToken cancellationToken = default);

        /// <summary>Aprueba o rechaza una resenna (Administrador).</summary>
        Task<Respuesta<ResenaDto>> ModerarAsync(int idResena, bool aprobar, CancellationToken cancellationToken = default);
    }
}
