using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using EventosCostaRica.Application.Mapping;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;

namespace EventosCostaRica.test
{
    // Mapper real con el perfil de la aplicacion: las pruebas tambien validan el mapeo
    public static class MapperFactory
    {
        public static IMapper Crear()
        {
            var configuracion = new MapperConfiguration(cfg => cfg.AddProfile<MapeoClases>(), NullLoggerFactory.Instance);
            return configuracion.CreateMapper();
        }
    }

    // Fecha fija para que las reglas de "evento futuro / ya realizado" no dependan del dia de ejecucion
    public class RelojFijo : IReloj
    {
        public static readonly DateTime Hoy = new(2026, 12, 6, 10, 0, 0);

        public DateTime Ahora => Hoy;
    }

    public static class Datos
    {
        public static Evento Evento(int id = 1, int filas = 10, int asientos = 10, int? disponibles = null, int diasHastaEvento = 10, bool activo = true) => new()
        {
            Id = id,
            Codigo = Domain.Evento.CrearCodigo(id),
            Nombre = $"Evento {id}",
            Descripcion = "Descripcion",
            Categoria = "Concierto",
            Lugar = "Teatro",
            FechaEvento = RelojFijo.Hoy.AddDays(diasHastaEvento),
            Precio = 10000,
            Filas = filas,
            AsientosPorFila = asientos,
            EntradasDisponibles = disponibles ?? filas * asientos,
            Activo = activo
        };
    }
}
