using AutoMapper;
using Microsoft.AspNetCore.Identity;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.Application.Services
{
    // Gestion de usuarios con ASP.NET Identity: UserManager se encarga de encriptar la contrasenna (hash),
    // validar duplicados (usuario y correo) y asignar roles
    public class UsuarioServicio : IUsuarioServicio
    {
        private const string MensajeCredenciales = "Usuario o contraseña incorrectos.";

        private readonly UserManager<Usuario> _userManager;
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly IMapper _mapper;
        private readonly IReloj _reloj;

        public UsuarioServicio(UserManager<Usuario> userManager, IUsuarioRepository usuarioRepository, IMapper mapper, IReloj reloj)
        {
            _userManager = userManager;
            _usuarioRepository = usuarioRepository;
            _mapper = mapper;
            _reloj = reloj;
        }

        public async Task<List<UsuarioDto>> ObtenerUsuariosAsync(CancellationToken cancellationToken = default)
        {
            var usuarios = await _usuarioRepository.ObtenerTodosConRolAsync(cancellationToken);
            return usuarios.Select(u => Mapear(u.Usuario, u.Rol)).ToList();
        }

        public async Task<UsuarioDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var usuario = await _userManager.FindByIdAsync(id.ToString());
            return usuario is null ? null : Mapear(usuario, await ObtenerRolAsync(usuario));
        }

        public async Task<Respuesta<UsuarioDto>> CrearAsync(UsuarioDto usuario, CancellationToken cancellationToken = default)
        {
            if (!Rol.EsValido(usuario.Rol))
            {
                return RespuestaFactory.Error<UsuarioDto>("El rol no es válido.");
            }

            if (string.IsNullOrWhiteSpace(usuario.Contrasenna))
            {
                return RespuestaFactory.Error<UsuarioDto>("La contraseña es obligatoria.");
            }

            var entidad = new Usuario
            {
                UserName = usuario.NombreUsuario.Trim(),
                Email = usuario.Correo.Trim(),
                NombreCompleto = usuario.NombreCompleto.Trim(),
                Activo = usuario.Activo,
                FechaCreacion = _reloj.Ahora
            };

            return await CrearConRolAsync(entidad, usuario.Contrasenna, usuario.Rol, "Usuario creado correctamente.");
        }

        public async Task<Respuesta<UsuarioDto>> RegistrarAsync(RegistroDto registro, CancellationToken cancellationToken = default)
        {
            var entidad = new Usuario
            {
                UserName = registro.NombreUsuario.Trim(),
                Email = registro.Correo.Trim(),
                NombreCompleto = registro.NombreCompleto.Trim(),
                Activo = true,
                FechaCreacion = _reloj.Ahora
            };

            // El registro publico siempre crea Asociados; los administradores solo los crea otro administrador
            return await CrearConRolAsync(entidad, registro.Contrasenna, Rol.Asociado, "¡Registro exitoso! Bienvenido a Eventos Costa Rica.");
        }

        public async Task<Respuesta<UsuarioDto>> ActualizarAsync(UsuarioDto usuario, int idUsuarioActual, CancellationToken cancellationToken = default)
        {
            var entidad = await _userManager.FindByIdAsync(usuario.Id.ToString());
            if (entidad is null)
            {
                return RespuestaFactory.Error<UsuarioDto>("El usuario no existe.", 404);
            }

            if (!Rol.EsValido(usuario.Rol))
            {
                return RespuestaFactory.Error<UsuarioDto>("El rol no es válido.");
            }

            var rolActual = await ObtenerRolAsync(entidad);
            if (entidad.Id == idUsuarioActual && (!usuario.Activo || usuario.Rol != rolActual))
            {
                return RespuestaFactory.Error<UsuarioDto>("No puede cambiar su propio rol ni inactivarse a sí mismo.");
            }

            entidad.UserName = usuario.NombreUsuario.Trim();
            entidad.Email = usuario.Correo.Trim();
            entidad.NombreCompleto = usuario.NombreCompleto.Trim();
            entidad.Activo = usuario.Activo;

            var resultado = await _userManager.UpdateAsync(entidad);
            if (!resultado.Succeeded)
            {
                return Error(resultado);
            }

            if (!string.IsNullOrWhiteSpace(usuario.Contrasenna))
            {
                // El token de restablecimiento valida la contrasenna nueva antes de reemplazar la actual
                var token = await _userManager.GeneratePasswordResetTokenAsync(entidad);
                resultado = await _userManager.ResetPasswordAsync(entidad, token, usuario.Contrasenna);
                if (!resultado.Succeeded)
                {
                    return Error(resultado);
                }
            }

            if (usuario.Rol != rolActual)
            {
                if (!string.IsNullOrEmpty(rolActual))
                {
                    await _userManager.RemoveFromRoleAsync(entidad, rolActual);
                }
                await _userManager.AddToRoleAsync(entidad, usuario.Rol);
            }

            return new Respuesta<UsuarioDto> { Mensaje = "Usuario actualizado correctamente.", Dato = Mapear(entidad, usuario.Rol) };
        }

        public async Task<Respuesta<UsuarioDto>> CambiarEstadoAsync(int id, bool activo, int idUsuarioActual, CancellationToken cancellationToken = default)
        {
            if (id == idUsuarioActual && !activo)
            {
                return RespuestaFactory.Error<UsuarioDto>("No puede inactivarse a sí mismo.");
            }

            var entidad = await _userManager.FindByIdAsync(id.ToString());
            if (entidad is null)
            {
                return RespuestaFactory.Error<UsuarioDto>("El usuario no existe.", 404);
            }

            entidad.Activo = activo;
            var resultado = await _userManager.UpdateAsync(entidad);
            if (!resultado.Succeeded)
            {
                return Error(resultado);
            }

            // Invalida las sesiones abiertas del usuario (la cookie deja de ser valida)
            await _userManager.UpdateSecurityStampAsync(entidad);

            return new Respuesta<UsuarioDto>
            {
                Mensaje = activo ? "Usuario activado." : "Usuario inactivado: ya no podrá iniciar sesión.",
                Dato = Mapear(entidad, await ObtenerRolAsync(entidad))
            };
        }

        public async Task<Respuesta<UsuarioDto>> EliminarAsync(int id, int idUsuarioActual, CancellationToken cancellationToken = default)
        {
            if (id == idUsuarioActual)
            {
                return RespuestaFactory.Error<UsuarioDto>("No puede eliminar su propio usuario.");
            }

            var entidad = await _userManager.FindByIdAsync(id.ToString());
            if (entidad is null)
            {
                return RespuestaFactory.Error<UsuarioDto>("El usuario no existe.", 404);
            }

            if (await _usuarioRepository.TieneOrdenesAsync(id, cancellationToken))
            {
                return RespuestaFactory.Error<UsuarioDto>("El usuario tiene compras registradas y no se puede eliminar. Puede inactivarlo.", 409);
            }

            var resultado = await _userManager.DeleteAsync(entidad);
            return resultado.Succeeded
                ? new Respuesta<UsuarioDto> { Mensaje = "Usuario eliminado correctamente." }
                : Error(resultado);
        }

        public async Task<Respuesta<UsuarioDto>> AutenticarAsync(LoginDto login, CancellationToken cancellationToken = default)
        {
            var nombre = login.NombreUsuario.Trim();

            // Se permite ingresar con el nombre de usuario o con el correo
            var usuario = await _userManager.FindByNameAsync(nombre)
                ?? await _userManager.FindByEmailAsync(nombre);

            if (usuario is null || !await _userManager.CheckPasswordAsync(usuario, login.Contrasenna))
            {
                return RespuestaFactory.Error<UsuarioDto>(MensajeCredenciales, 401);
            }

            if (!usuario.PuedeIniciarSesion())
            {
                return RespuestaFactory.Error<UsuarioDto>("Su usuario está inactivo. Contacte al administrador.", 403);
            }

            usuario.RegistrarConexion(_reloj.Ahora);
            await _userManager.UpdateAsync(usuario);

            return new Respuesta<UsuarioDto> { Mensaje = "Sesión iniciada.", Dato = Mapear(usuario, await ObtenerRolAsync(usuario)) };
        }

        private async Task<Respuesta<UsuarioDto>> CrearConRolAsync(Usuario entidad, string contrasenna, string rol, string mensaje)
        {
            // CreateAsync valida usuario/correo duplicados y la politica de contrasennas, y guarda el hash
            var resultado = await _userManager.CreateAsync(entidad, contrasenna);
            if (!resultado.Succeeded)
            {
                return Error(resultado);
            }

            await _userManager.AddToRoleAsync(entidad, rol);
            return new Respuesta<UsuarioDto> { Mensaje = mensaje, Dato = Mapear(entidad, rol) };
        }

        private async Task<string> ObtenerRolAsync(Usuario usuario)
        {
            return (await _userManager.GetRolesAsync(usuario)).FirstOrDefault() ?? string.Empty;
        }

        private UsuarioDto Mapear(Usuario usuario, string rol)
        {
            var dto = _mapper.Map<UsuarioDto>(usuario);
            dto.Rol = rol;
            return dto;
        }

        private static Respuesta<UsuarioDto> Error(IdentityResult resultado)
        {
            return RespuestaFactory.Error<UsuarioDto>(string.Join(" ", resultado.Errors.Select(e => e.Description)));
        }
    }
}
