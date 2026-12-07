using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;

namespace EventosCostaRica.API.Controllers
{
    // CRUD de usuarios: solo Administrador
    [Authorize(Roles = Rol.Administrador)]
    [Route("api/usuarios")]
    public class UsuariosController : ApiControladorBase
    {
        private readonly IUsuarioServicio _usuarioServicio;

        public UsuariosController(IUsuarioServicio usuarioServicio)
        {
            _usuarioServicio = usuarioServicio;
        }

        [HttpGet]
        public async Task<ActionResult<List<UsuarioDto>>> ObtenerTodos(CancellationToken cancellationToken)
        {
            return Ok(await _usuarioServicio.ObtenerUsuariosAsync(cancellationToken));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<UsuarioDto>> ObtenerPorId(int id, CancellationToken cancellationToken)
        {
            var usuario = await _usuarioServicio.ObtenerPorIdAsync(id, cancellationToken);
            return usuario is null ? NotFound() : Ok(usuario);
        }

        [HttpPost]
        public async Task<ActionResult<Respuesta<UsuarioDto>>> Crear(UsuarioDto usuario, CancellationToken cancellationToken)
        {
            return Resultado(await _usuarioServicio.CrearAsync(usuario, cancellationToken));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<Respuesta<UsuarioDto>>> Actualizar(int id, UsuarioDto usuario, CancellationToken cancellationToken)
        {
            if (id != usuario.Id)
            {
                return Resultado(RespuestaFactory.Error<UsuarioDto>("El id de la ruta no coincide con el del usuario."));
            }

            return Resultado(await _usuarioServicio.ActualizarAsync(usuario, IdUsuarioActual(), cancellationToken));
        }

        /// <summary>
        /// Activa o inactiva un usuario (los inactivos no pueden iniciar sesion).
        /// </summary>
        [HttpPatch("{id:int}/estado")]
        public async Task<ActionResult<Respuesta<UsuarioDto>>> CambiarEstado(int id, CambiarEstadoDto estado, CancellationToken cancellationToken)
        {
            return Resultado(await _usuarioServicio.CambiarEstadoAsync(id, estado.Activo, IdUsuarioActual(), cancellationToken));
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult<Respuesta<UsuarioDto>>> Eliminar(int id, CancellationToken cancellationToken)
        {
            return Resultado(await _usuarioServicio.EliminarAsync(id, IdUsuarioActual(), cancellationToken));
        }
    }
}
