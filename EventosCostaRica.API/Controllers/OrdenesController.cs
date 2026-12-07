using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;

namespace EventosCostaRica.API.Controllers
{
    [Authorize(Roles = Rol.Asociado)]
    [Route("api/ordenes")]
    public class OrdenesController : ApiControladorBase
    {
        private readonly IOrdenServicio _ordenServicio;

        public OrdenesController(IOrdenServicio ordenServicio)
        {
            _ordenServicio = ordenServicio;
        }

        /// <summary>
        /// Historial de compras del usuario con sus tickets.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<List<OrdenDto>>> ObtenerHistorial(CancellationToken cancellationToken)
        {
            return Ok(await _ordenServicio.ObtenerHistorialAsync(IdUsuarioActual(), cancellationToken));
        }
    }
}
