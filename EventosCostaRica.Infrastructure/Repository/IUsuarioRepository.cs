namespace EventosCostaRica.Infrastructure.Repository;

// Consultas de lectura sobre los usuarios de Identity. Las escrituras (crear, contrasenna, roles)
// se hacen con UserManager de ASP.NET Identity en la capa de aplicacion
public interface IUsuarioRepository
{
    Task<List<UsuarioConRol>> ObtenerTodosConRolAsync(CancellationToken cancellationToken = default);

    Task<bool> TieneOrdenesAsync(int idUsuario, CancellationToken cancellationToken = default);
}
