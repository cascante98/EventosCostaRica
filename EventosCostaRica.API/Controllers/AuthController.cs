using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Seguridad;
using EventosCostaRica.Application.Services;

namespace EventosCostaRica.API.Controllers
{
    [Route("api/auth")]
    public class AuthController : ApiControladorBase
    {
        private readonly IUsuarioServicio _usuarioServicio;
        private readonly IGeneradorToken _generadorToken;

        public AuthController(IUsuarioServicio usuarioServicio, IGeneradorToken generadorToken)
        {
            _usuarioServicio = usuarioServicio;
            _generadorToken = generadorToken;
        }

        /// <summary>
        /// Inicia sesion (ASP.NET Identity) y devuelve un token JWT para el encabezado Authorization: Bearer {token}.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("login")]
        [ProducesResponseType<Respuesta<TokenDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<Respuesta<TokenDto>>(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<Respuesta<TokenDto>>> Login(LoginDto login, CancellationToken cancellationToken)
        {
            var autenticacion = await _usuarioServicio.AutenticarAsync(login, cancellationToken);
            if (!autenticacion.EsCorrecto || autenticacion.Dato is null)
            {
                return Resultado(RespuestaFactory.Error<TokenDto>(autenticacion.Mensaje, autenticacion.Codigo));
            }

            var usuario = autenticacion.Dato;
            return Ok(new Respuesta<TokenDto>
            {
                Mensaje = "Sesión iniciada correctamente.",
                Dato = _generadorToken.Generar(usuario.Id, usuario.NombreUsuario, usuario.Rol)
            });
        }
    }
}
