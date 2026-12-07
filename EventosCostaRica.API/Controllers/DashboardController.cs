using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;

namespace EventosCostaRica.API.Controllers
{
    [Authorize(Roles = Rol.Administrador)]
    [Route("api/dashboard")]
    public class DashboardController : ApiControladorBase
    {
        private readonly IDashboardServicio _dashboardServicio;

        public DashboardController(IDashboardServicio dashboardServicio)
        {
            _dashboardServicio = dashboardServicio;
        }

        /// <summary>
        /// Estadisticas y datos de los graficos del panel de administracion (GET asincrono).
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<DashboardDto>> Obtener(CancellationToken cancellationToken)
        {
            return Ok(await _dashboardServicio.ObtenerAsync(cancellationToken));
        }
    }
}
