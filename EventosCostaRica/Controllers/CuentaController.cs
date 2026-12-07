using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;

namespace EventosCostaRica.Controllers
{
    // Login, registro y logout con ASP.NET Identity
    public class CuentaController : ControladorBase
    {
        private readonly IUsuarioServicio _usuarioServicio;
        private readonly UserManager<Usuario> _userManager;
        private readonly SignInManager<Usuario> _signInManager;

        public CuentaController(IUsuarioServicio usuarioServicio, UserManager<Usuario> userManager, SignInManager<Usuario> signInManager)
        {
            _usuarioServicio = usuarioServicio;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return View(new LoginDto { ReturnUrl = returnUrl });
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(LoginDto login, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(login);
            }

            // El servicio valida contrasenna y estado, y registra la ultima conexion
            var respuesta = await _usuarioServicio.AutenticarAsync(login, cancellationToken);
            if (!respuesta.EsCorrecto || respuesta.Dato is null)
            {
                ModelState.AddModelError(string.Empty, respuesta.Mensaje);
                return View(login);
            }

            await IniciarSesionAsync(respuesta.Dato.Id);

            // Se evita "open redirect": solo se permiten URL locales
            if (!string.IsNullOrEmpty(login.ReturnUrl) && Url.IsLocalUrl(login.ReturnUrl))
            {
                return LocalRedirect(login.ReturnUrl);
            }

            return User.IsInRole(Rol.Administrador) || respuesta.Dato.Rol == Rol.Administrador
                ? RedirectToAction("Index", "Dashboard")
                : RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Registro(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return View(new RegistroDto { ReturnUrl = returnUrl });
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Registro(RegistroDto registro, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(registro);
            }

            var respuesta = await _usuarioServicio.RegistrarAsync(registro, cancellationToken);
            if (!respuesta.EsCorrecto || respuesta.Dato is null)
            {
                ModelState.AddModelError(string.Empty, respuesta.Mensaje);
                return View(registro);
            }

            // Despues de registrarse queda con la sesion iniciada
            await _usuarioServicio.AutenticarAsync(new LoginDto { NombreUsuario = registro.NombreUsuario, Contrasenna = registro.Contrasenna }, cancellationToken);
            await IniciarSesionAsync(respuesta.Dato.Id);

            TempData["Exito"] = respuesta.Mensaje;

            // Si venia de elegir asientos, vuelve al mapa con su seleccion
            if (!string.IsNullOrEmpty(registro.ReturnUrl) && Url.IsLocalUrl(registro.ReturnUrl))
            {
                return LocalRedirect(registro.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        public IActionResult AccesoDenegado()
        {
            return View();
        }

        /// <summary>
        /// Crea la cookie de Identity agregando el nombre completo como claim (se muestra en el menu).
        /// </summary>
        private async Task IniciarSesionAsync(int idUsuario)
        {
            var usuario = await _userManager.FindByIdAsync(idUsuario.ToString())
                ?? throw new InvalidOperationException("El usuario no existe.");

            await _signInManager.SignInWithClaimsAsync(usuario, isPersistent: false, [new Claim("NombreCompleto", usuario.NombreCompleto)]);
        }
    }
}
