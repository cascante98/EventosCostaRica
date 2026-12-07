using EventosCostaRica.Application.Dtos;

namespace EventosCostaRica.Application.Services
{
    public interface IEventoServicio
    {
        /// <summary>Cartelera publica: eventos activos y futuros, opcionalmente por categoria.</summary>
        Task<List<EventoDto>> ObtenerCarteleraAsync(string? categoria = null, CancellationToken cancellationToken = default);

        /// <summary>Todos los eventos (activos, inactivos y realizados). Solo Administrador.</summary>
        Task<List<EventoDto>> ObtenerTodosAsync(CancellationToken cancellationToken = default);

        /// <summary>Detalle de un evento. Con soloActivos = true no devuelve eventos inactivos.</summary>
        Task<EventoDto?> ObtenerPorIdAsync(int id, bool soloActivos, CancellationToken cancellationToken = default);

        /// <summary>Mapa de asientos indicando los vendidos y los que ya estan en el carrito del usuario.</summary>
        Task<MapaAsientosDto?> ObtenerMapaAsientosAsync(int idEvento, int idUsuario, CancellationToken cancellationToken = default);

        /// <summary>Crea un evento con al menos 3 imagenes guardadas en la BD.</summary>
        Task<Respuesta<EventoDto>> CrearAsync(EventoDto evento, List<ImagenSubidaDto> imagenes, CancellationToken cancellationToken = default);

        /// <summary>Actualiza un evento. Si se envian imagenes (minimo 3) reemplazan a las actuales.</summary>
        Task<Respuesta<EventoDto>> ActualizarAsync(EventoDto evento, List<ImagenSubidaDto> imagenes, CancellationToken cancellationToken = default);

        Task<Respuesta<EventoDto>> CambiarEstadoAsync(int id, bool activo, CancellationToken cancellationToken = default);

        /// <summary>Elimina un evento solo si no tiene ventas (si tiene, se debe inactivar).</summary>
        Task<Respuesta<EventoDto>> EliminarAsync(int id, CancellationToken cancellationToken = default);

        Task<ImagenDto?> ObtenerImagenAsync(int idImagen, CancellationToken cancellationToken = default);
    }
}
