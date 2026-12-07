using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using EventosCostaRica.Domain;

namespace EventosCostaRica.Filtros
{
    // Filtro de accion (Unidad 6): antes de ejecutar cualquier accion revisa que el usuario con sesion
    // siga existiendo y este activo. Si el administrador lo inactivo, cierra la sesion y lo envia al login
    public class FiltroUsuarioActivo : IAsyncActionFilter
    {
        private readonly UserManager<Usuario> _userManager;
        private readonly SignInManager<Usuario> _signInManager;
        private readonly ITempDataDictionaryFactory _tempDataFactory;

        public FiltroUsuarioActivo(UserManager<Usuario> userManager, SignInManager<Usuario> signInManager, ITempDataDictionaryFactory tempDataFactory)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tempDataFactory = tempDataFactory;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var principal = context.HttpContext.User;
            if (principal.Identity?.IsAuthenticated == true)
            {
                var usuario = await _userManager.GetUserAsync(principal);
                if (usuario is null || !usuario.PuedeIniciarSesion())
                {
                    await _signInManager.SignOutAsync();
                    _tempDataFactory.GetTempData(context.HttpContext)["Mensaje"] = "Su usuario fue inactivado. Contacte al administrador.";
                    context.Result = new RedirectToActionResult("Login", "Cuenta", null);
                    return;
                }
            }

            await next();
        }
    }
}
