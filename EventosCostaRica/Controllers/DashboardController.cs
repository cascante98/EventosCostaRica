using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Domain;

namespace EventosCostaRica.Controllers
{
    // Solo Administrador. La vista consume la Web API por AJAX (GET/POST/PUT/PATCH/DELETE)
    [Authorize(Roles = Rol.Administrador)]
    public class DashboardController : ControladorBase
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
