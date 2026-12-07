using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;
using EventosCostaRica.Models;

namespace EventosCostaRica.Controllers
{
    // Cartelera publica: los usuarios no registrados pueden navegar los eventos y ver su detalle
    [AllowAnonymous]
    public class HomeController : ControladorBase
    {
        private readonly IEventoServicio _eventoServicio;
        private readonly IResenaServicio _resenaServicio;

        public HomeController(IEventoServicio eventoServicio, IResenaServicio resenaServicio)
        {
            _eventoServicio = eventoServicio;
            _resenaServicio = resenaServicio;
        }

        /// <summary>
        /// Cartelera de eventos activos y futuros, con filtro opcional por categoria.
        /// </summary>
        public async Task<IActionResult> Index(string? categoria, CancellationToken cancellationToken)
        {
            ViewBag.Categoria = Categoria.EsValida(categoria) ? categoria : null;
            return View(await _eventoServicio.ObtenerCarteleraAsync(ViewBag.Categoria as string, cancellationToken));
        }

        /// <summary>
        /// Detalle del evento con su galeria de imagenes y las resennas aprobadas.
        /// </summary>
        public async Task<IActionResult> Detalle(int id, CancellationToken cancellationToken)
        {
            var evento = await _eventoServicio.ObtenerPorIdAsync(id, soloActivos: !User.IsInRole(Rol.Administrador), cancellationToken);
            if (evento is null)
            {
                return NotFound();
            }

            return View(new DetalleEventoViewModel
            {
                Evento = evento,
                Resenas = await _resenaServicio.ObtenerAprobadasAsync(id, cancellationToken)
            });
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
