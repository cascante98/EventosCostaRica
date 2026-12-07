using Microsoft.EntityFrameworkCore;
using EventosCostaRica.Infrastructure.Data;

namespace EventosCostaRica.Infrastructure.Repository;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly ApplicationDbContext _context;

    public UsuarioRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<UsuarioConRol>> ObtenerTodosConRolAsync(CancellationToken cancellationToken = default)
    {
        // Join con las tablas de Identity (AspNetUserRoles, AspNetRoles) en una sola consulta
        var consulta =
            from usuario in _context.Users.AsNoTracking()
            join usuarioRol in _context.UserRoles on usuario.Id equals usuarioRol.UserId into roles
            from usuarioRol in roles.DefaultIfEmpty()
            join rol in _context.Roles on usuarioRol.RoleId equals rol.Id into nombres
            from rol in nombres.DefaultIfEmpty()
            orderby usuario.UserName
            select new { usuario, Rol = rol != null ? rol.Name : null };

        var resultado = await consulta.ToListAsync(cancellationToken);
        return resultado.Select(r => new UsuarioConRol(r.usuario, r.Rol ?? string.Empty)).ToList();
    }

    public async Task<bool> TieneOrdenesAsync(int idUsuario, CancellationToken cancellationToken = default)
    {
        return await _context.Ordenes.AnyAsync(o => o.FkUsuario == idUsuario, cancellationToken);
    }
}
