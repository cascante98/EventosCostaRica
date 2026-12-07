using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;

namespace EventosCostaRica.API.Controllers
{
    [Route("api/eventos")]
    public class EventosController : ApiControladorBase
    {
        private const long LimiteSubida = 15 * 1024 * 1024; // 6 imagenes de hasta 2 MB + datos del formulario

        private readonly IEventoServicio _eventoServicio;

        public EventosController(IEventoServicio eventoServicio)
        {
            _eventoServicio = eventoServicio;
        }

        /// <summary>
        /// Cartelera publica: eventos activos y futuros. Opcionalmente filtra por categoria.
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult<List<EventoDto>>> ObtenerCartelera([FromQuery] string? categoria, CancellationToken cancellationToken)
        {
            return Ok(await _eventoServicio.ObtenerCarteleraAsync(categoria, cancellationToken));
        }

        /// <summary>
        /// Todos los eventos, incluidos inactivos y realizados. Solo Administrador.
        /// </summary>
        [Authorize(Roles = Rol.Administrador)]
        [HttpGet("todos")]
        public async Task<ActionResult<List<EventoDto>>> ObtenerTodos(CancellationToken cancellationToken)
        {
            return Ok(await _eventoServicio.ObtenerTodosAsync(cancellationToken));
        }

        /// <summary>
        /// Detalle de un evento. Los inactivos solo los ve el Administrador.
        /// </summary>
        [AllowAnonymous]
        [HttpGet("{id:int}")]
        [ProducesResponseType<EventoDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<EventoDto>> ObtenerPorId(int id, CancellationToken cancellationToken)
        {
            var evento = await _eventoServicio.ObtenerPorIdAsync(id, soloActivos: !User.IsInRole(Rol.Administrador), cancellationToken);
            return evento is null ? NotFound() : Ok(evento);
        }

        /// <summary>
        /// Mapa de asientos: vendidos y, si hay token, los que ya estan en el carrito del usuario.
        /// </summary>
        [AllowAnonymous]
        [HttpGet("{id:int}/asientos")]
        public async Task<ActionResult<MapaAsientosDto>> ObtenerAsientos(int id, CancellationToken cancellationToken)
        {
            var mapa = await _eventoServicio.ObtenerMapaAsientosAsync(id, IdUsuarioActual(), cancellationToken);
            return mapa is null ? NotFound() : Ok(mapa);
        }

        /// <summary>
        /// Devuelve una imagen del evento guardada en la base de datos.
        /// </summary>
        [AllowAnonymous]
        [HttpGet("imagenes/{idImagen:int}")]
        [Produces("image/jpeg", "image/png", "image/webp", "image/gif", "image/svg+xml")]
        [ResponseCache(Duration = 3600)]
        public async Task<IActionResult> ObtenerImagen(int idImagen, CancellationToken cancellationToken)
        {
            var imagen = await _eventoServicio.ObtenerImagenAsync(idImagen, cancellationToken);
            return imagen is null ? NotFound() : File(imagen.Contenido, imagen.TipoContenido);
        }

        /// <summary>
        /// Crea un evento (multipart/form-data) con entre 3 y 6 imagenes. Solo Administrador.
        /// </summary>
        [Authorize(Roles = Rol.Administrador)]
        [HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(LimiteSubida)]
        public async Task<ActionResult<Respuesta<EventoDto>>> Crear([FromForm] EventoDto evento, [FromForm] List<IFormFile> imagenes, CancellationToken cancellationToken)
        {
            var archivos = await LeerImagenesAsync(imagenes, cancellationToken);
            return Resultado(await _eventoServicio.CrearAsync(evento, archivos, cancellationToken));
        }

        /// <summary>
        /// Actualiza un evento. Si se envian imagenes (minimo 3) reemplazan a las actuales. Solo Administrador.
        /// </summary>
        [Authorize(Roles = Rol.Administrador)]
        [HttpPut("{id:int}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(LimiteSubida)]
        public async Task<ActionResult<Respuesta<EventoDto>>> Actualizar(int id, [FromForm] EventoDto evento, [FromForm] List<IFormFile> imagenes, CancellationToken cancellationToken)
        {
            if (id != evento.Id)
            {
                return Resultado(RespuestaFactory.Error<EventoDto>("El id de la ruta no coincide con el del evento."));
            }

            var archivos = await LeerImagenesAsync(imagenes, cancellationToken);
            return Resultado(await _eventoServicio.ActualizarAsync(evento, archivos, cancellationToken));
        }

        /// <summary>
        /// Activa o inactiva un evento (los inactivos no aparecen en la cartelera). Solo Administrador.
        /// </summary>
        [Authorize(Roles = Rol.Administrador)]
        [HttpPatch("{id:int}/estado")]
        public async Task<ActionResult<Respuesta<EventoDto>>> CambiarEstado(int id, CambiarEstadoDto estado, CancellationToken cancellationToken)
        {
            return Resultado(await _eventoServicio.CambiarEstadoAsync(id, estado.Activo, cancellationToken));
        }

        /// <summary>
        /// Elimina un evento sin ventas. Solo Administrador.
        /// </summary>
        [Authorize(Roles = Rol.Administrador)]
        [HttpDelete("{id:int}")]
        public async Task<ActionResult<Respuesta<EventoDto>>> Eliminar(int id, CancellationToken cancellationToken)
        {
            return Resultado(await _eventoServicio.EliminarAsync(id, cancellationToken));
        }
    }
}
