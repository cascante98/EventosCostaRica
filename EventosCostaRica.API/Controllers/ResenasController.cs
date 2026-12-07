using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;

namespace EventosCostaRica.API.Controllers
{
    [Route("api/resenas")]
    public class ResenasController : ApiControladorBase
    {
        private readonly IResenaServicio _resenaServicio;

        public ResenasController(IResenaServicio resenaServicio)
        {
            _resenaServicio = resenaServicio;
        }

        /// <summary>
        /// Resennas aprobadas de un evento (publicas).
        /// </summary>
        [AllowAnonymous]
        [HttpGet("evento/{idEvento:int}")]
        public async Task<ActionResult<List<ResenaDto>>> ObtenerDeEvento(int idEvento, CancellationToken cancellationToken)
        {
            return Ok(await _resenaServicio.ObtenerAprobadasAsync(idEvento, cancellationToken));
        }

        /// <summary>
        /// Indica si el asociado puede escribir una resenna del evento.
        /// </summary>
        [Authorize(Roles = Rol.Asociado)]
        [HttpGet("permiso/{idEvento:int}")]
        public async Task<ActionResult<PermisoResenaDto>> VerificarPermiso(int idEvento, CancellationToken cancellationToken)
        {
            return Ok(await _resenaServicio.VerificarPermisoAsync(IdUsuarioActual(), idEvento, cancellationToken));
        }

        /// <summary>
        /// Registra una resenna (queda Pendiente hasta que el Administrador la apruebe).
        /// </summary>
        [Authorize(Roles = Rol.Asociado)]
        [HttpPost]
        public async Task<ActionResult<Respuesta<ResenaDto>>> Crear(CrearResenaDto resena, CancellationToken cancellationToken)
        {
            return Resultado(await _resenaServicio.CrearAsync(IdUsuarioActual(), resena, cancellationToken));
        }

        /// <summary>
        /// Resennas para moderar. Estado: Pendiente, Aprobada, Rechazada (vacio = todas). Solo Administrador.
        /// </summary>
        [Authorize(Roles = Rol.Administrador)]
        [HttpGet]
        public async Task<ActionResult<List<ResenaDto>>> ObtenerParaModerar([FromQuery] string? estado, CancellationToken cancellationToken)
        {
            return Ok(await _resenaServicio.ObtenerParaModerarAsync(estado, cancellationToken));
        }

        /// <summary>
        /// Aprueba o rechaza una resenna sin recargar la pagina (PUT). Solo Administrador.
        /// </summary>
        [Authorize(Roles = Rol.Administrador)]
        [HttpPut("{id:int}/moderar")]
        public async Task<ActionResult<Respuesta<ResenaDto>>> Moderar(int id, ModerarResenaDto moderacion, CancellationToken cancellationToken)
        {
            return Resultado(await _resenaServicio.ModerarAsync(id, moderacion.Aprobar, cancellationToken));
        }
    }
}
