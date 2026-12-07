using EventosCostaRica.Application.Dtos;

namespace EventosCostaRica.Application.Services
{
    public interface IUsuarioServicio
    {
        Task<List<UsuarioDto>> ObtenerUsuariosAsync(CancellationToken cancellationToken = default);

        Task<UsuarioDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>Crea un usuario con el rol indicado (Administrador).</summary>
        Task<Respuesta<UsuarioDto>> CrearAsync(UsuarioDto usuario, CancellationToken cancellationToken = default);

        /// <summary>Actualiza datos, rol, estado y opcionalmente la contrasenna (Administrador).</summary>
        Task<Respuesta<UsuarioDto>> ActualizarAsync(UsuarioDto usuario, int idUsuarioActual, CancellationToken cancellationToken = default);

        Task<Respuesta<UsuarioDto>> CambiarEstadoAsync(int id, bool activo, int idUsuarioActual, CancellationToken cancellationToken = default);

        /// <summary>Elimina un usuario sin compras (con compras se debe inactivar).</summary>
        Task<Respuesta<UsuarioDto>> EliminarAsync(int id, int idUsuarioActual, CancellationToken cancellationToken = default);

        /// <summary>Registro publico: crea el usuario con rol Asociado.</summary>
        Task<Respuesta<UsuarioDto>> RegistrarAsync(RegistroDto registro, CancellationToken cancellationToken = default);

        /// <summary>Valida usuario, contrasenna y estado; registra la ultima conexion.</summary>
        Task<Respuesta<UsuarioDto>> AutenticarAsync(LoginDto login, CancellationToken cancellationToken = default);
    }
}
