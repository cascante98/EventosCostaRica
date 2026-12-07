using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Controllers
{
    // Comportamiento comun a los controladores: obtener el id del usuario autenticado
    public abstract class ControladorBase : Controller
    {
        protected int IdUsuarioActual()
        {
            var valor = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(valor, out var id) ? id : 0;
        }
    }
}
