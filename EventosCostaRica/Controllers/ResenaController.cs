using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Domain;

namespace EventosCostaRica.Controllers
{
    // Moderacion de resennas: solo Administrador. Aprobar/rechazar se hace por AJAX (PUT a la Web API)
    [Authorize(Roles = Rol.Administrador)]
    public class ResenaController : ControladorBase
    {
        public IActionResult Moderacion()
        {
            return View();
        }
    }
}
