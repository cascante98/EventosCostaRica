using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using EventosCostaRica.Application.Dtos;

namespace EventosCostaRica.API.Filtros
{
    // Filtro de excepciones (Unidad 6): cualquier excepcion no controlada en un controlador de la API
    // se registra en el log y se devuelve con el formato estandar Respuesta, sin exponer detalles internos
    public class FiltroExcepcionesApi : IExceptionFilter
    {
        private readonly ILogger<FiltroExcepcionesApi> _logger;

        public FiltroExcepcionesApi(ILogger<FiltroExcepcionesApi> logger)
        {
            _logger = logger;
        }

        public void OnException(ExceptionContext context)
        {
            _logger.LogError(context.Exception, "Error no controlado en {Ruta}", context.HttpContext.Request.Path);

            var respuesta = context.Exception switch
            {
                DbUpdateException => RespuestaFactory.Error<object>("No se pudo guardar: los datos están duplicados o relacionados con otros registros.", StatusCodes.Status409Conflict),
                KeyNotFoundException => RespuestaFactory.Error<object>("No se encontró el recurso.", StatusCodes.Status404NotFound),
                OperationCanceledException => RespuestaFactory.Error<object>("La operación fue cancelada.", 499),
                _ => RespuestaFactory.Error<object>("Ocurrió un error inesperado en la API.", StatusCodes.Status500InternalServerError)
            };

            context.Result = new ObjectResult(respuesta) { StatusCode = respuesta.Codigo };
            context.ExceptionHandled = true;
        }
    }
}
