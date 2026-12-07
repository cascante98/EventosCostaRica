using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;

namespace EventosCostaRica.Controllers
{
    // Carrito e historial: solo Asociados (el Administrador no compra). El mapa de asientos es publico:
    // cualquiera puede verlo, pero para agregar al carrito se pide iniciar sesion.
    // Las acciones solo devuelven vistas; los datos se cargan y envian por AJAX a la Web API
    [Authorize(Roles = Rol.Asociado)]
    public class CompraController : ControladorBase
    {
        private readonly IEventoServicio _eventoServicio;

        public CompraController(IEventoServicio eventoServicio)
        {
            _eventoServicio = eventoServicio;
        }

        /// <summary>
        /// Mapa de asientos del evento. Publico: un visitante puede ver y elegir asientos,
        /// y al agregar al carrito se le pide iniciar sesion (la seleccion se conserva).
        /// </summary>
        [AllowAnonymous]
        public async Task<IActionResult> Asientos(int id, CancellationToken cancellationToken)
        {
            var mapa = await _eventoServicio.ObtenerMapaAsientosAsync(id, IdUsuarioActual(), cancellationToken);
            if (mapa is null)
            {
                return NotFound();
            }

            if (mapa.Evento.YaOcurrio || mapa.Evento.EstaAgotado)
            {
                TempData["Mensaje"] = mapa.Evento.YaOcurrio ? "El evento ya se realizó." : "El evento está agotado.";
                return RedirectToAction("Detalle", "Home", new { id });
            }

            return View(mapa);
        }

        public IActionResult Carrito()
        {
            return View();
        }

        public IActionResult Historial()
        {
            return View();
        }
    }
}
