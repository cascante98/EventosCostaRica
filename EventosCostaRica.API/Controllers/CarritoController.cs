using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;

namespace EventosCostaRica.API.Controllers
{
    // Carrito y compra: solo Asociados (el Administrador no compra)
    [Authorize(Roles = Rol.Asociado)]
    [Route("api/carrito")]
    public class CarritoController : ApiControladorBase
    {
        private readonly ICarritoServicio _carritoServicio;

        public CarritoController(ICarritoServicio carritoServicio)
        {
            _carritoServicio = carritoServicio;
        }

        /// <summary>
        /// Carrito del usuario agrupado por evento, con avisos de disponibilidad.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<CarritoDto>> Obtener(CancellationToken cancellationToken)
        {
            return Ok(await _carritoServicio.ObtenerAsync(IdUsuarioActual(), cancellationToken));
        }

        /// <summary>
        /// Agrega asientos al carrito (POST asincrono). No descuenta aforo.
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<Respuesta<CarritoDto>>> Agregar(AgregarCarritoDto peticion, CancellationToken cancellationToken)
        {
            return Resultado(await _carritoServicio.AgregarAsync(IdUsuarioActual(), peticion, cancellationToken));
        }

        /// <summary>
        /// Quita una entrada del carrito.
        /// </summary>
        [HttpDelete("items/{idItem:int}")]
        public async Task<ActionResult<Respuesta<CarritoDto>>> Quitar(int idItem, CancellationToken cancellationToken)
        {
            return Resultado(await _carritoServicio.QuitarAsync(IdUsuarioActual(), idItem, cancellationToken));
        }

        /// <summary>
        /// Vacia el carrito.
        /// </summary>
        [HttpDelete]
        public async Task<ActionResult<Respuesta<CarritoDto>>> Vaciar(CancellationToken cancellationToken)
        {
            return Resultado(await _carritoServicio.VaciarAsync(IdUsuarioActual(), cancellationToken));
        }

        /// <summary>
        /// Confirma la compra: valida y decrementa el aforo en una transaccion, genera la orden y los tickets.
        /// </summary>
        [HttpPost("confirmar")]
        [ProducesResponseType<Respuesta<OrdenDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<Respuesta<OrdenDto>>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<Respuesta<OrdenDto>>> Confirmar(CancellationToken cancellationToken)
        {
            return Resultado(await _carritoServicio.ConfirmarAsync(IdUsuarioActual(), cancellationToken));
        }
    }
}
