using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using EventosCostaRica.Application.Dtos;

namespace EventosCostaRica.API.Controllers
{
    [ApiController]
    [Produces("application/json")]
    public abstract class ApiControladorBase : ControllerBase
    {
        /// <summary>
        /// Id del usuario que viene en el token JWT (0 si la peticion es anonima).
        /// </summary>
        protected int IdUsuarioActual()
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
        }

        /// <summary>
        /// Convierte la Respuesta del servicio en el codigo HTTP correspondiente (200, 400, 404, 409...).
        /// </summary>
        protected ActionResult<Respuesta<T>> Resultado<T>(Respuesta<T> respuesta)
        {
            return respuesta.EsCorrecto ? Ok(respuesta) : StatusCode(respuesta.Codigo, respuesta);
        }

        /// <summary>
        /// Convierte los archivos recibidos (multipart/form-data) en DTOs para la capa de aplicacion.
        /// </summary>
        protected static async Task<List<ImagenSubidaDto>> LeerImagenesAsync(IEnumerable<IFormFile>? archivos, CancellationToken cancellationToken)
        {
            var imagenes = new List<ImagenSubidaDto>();
            foreach (var archivo in archivos ?? [])
            {
                using var memoria = new MemoryStream();
                await archivo.CopyToAsync(memoria, cancellationToken);
                imagenes.Add(new ImagenSubidaDto
                {
                    NombreArchivo = archivo.FileName,
                    TipoContenido = archivo.ContentType,
                    Contenido = memoria.ToArray()
                });
            }
            return imagenes;
        }
    }
}
