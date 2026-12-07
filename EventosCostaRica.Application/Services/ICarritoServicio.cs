using EventosCostaRica.Application.Dtos;

namespace EventosCostaRica.Application.Services
{
    public interface ICarritoServicio
    {
        Task<CarritoDto> ObtenerAsync(int idUsuario, CancellationToken cancellationToken = default);

        /// <summary>Agrega asientos al carrito. NO descuenta aforo (eso ocurre al confirmar).</summary>
        Task<Respuesta<CarritoDto>> AgregarAsync(int idUsuario, AgregarCarritoDto peticion, CancellationToken cancellationToken = default);

        Task<Respuesta<CarritoDto>> QuitarAsync(int idUsuario, int idItem, CancellationToken cancellationToken = default);

        Task<Respuesta<CarritoDto>> VaciarAsync(int idUsuario, CancellationToken cancellationToken = default);

        /// <summary>Confirma la compra de todo el carrito con control de aforo transaccional.</summary>
        Task<Respuesta<OrdenDto>> ConfirmarAsync(int idUsuario, CancellationToken cancellationToken = default);
    }
}
