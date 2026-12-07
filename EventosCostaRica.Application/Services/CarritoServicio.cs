using AutoMapper;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.Application.Services
{
    public class CarritoServicio : ICarritoServicio
    {
        private readonly ICarritoRepository _carritoRepository;
        private readonly IEventoRepository _eventoRepository;
        private readonly ITicketRepository _ticketRepository;
        private readonly IOrdenRepository _ordenRepository;
        private readonly IMapper _mapper;
        private readonly IReloj _reloj;

        public CarritoServicio(ICarritoRepository carritoRepository, IEventoRepository eventoRepository, ITicketRepository ticketRepository,
            IOrdenRepository ordenRepository, IMapper mapper, IReloj reloj)
        {
            _carritoRepository = carritoRepository;
            _eventoRepository = eventoRepository;
            _ticketRepository = ticketRepository;
            _ordenRepository = ordenRepository;
            _mapper = mapper;
            _reloj = reloj;
        }

        public async Task<CarritoDto> ObtenerAsync(int idUsuario, CancellationToken cancellationToken = default)
        {
            var items = await _carritoRepository.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
            var carrito = new CarritoDto();

            foreach (var grupo in items.GroupBy(i => i.FkEvento))
            {
                var evento = grupo.First().FkEventoNavigation;
                var ocupados = await _ticketRepository.ObtenerAsientosOcupadosAsync(evento.Id, cancellationToken);

                var eventoCarrito = new CarritoEventoDto
                {
                    IdEvento = evento.Id,
                    CodigoEvento = evento.Codigo,
                    NombreEvento = evento.Nombre,
                    Lugar = evento.Lugar,
                    FechaEvento = evento.FechaEvento,
                    PrecioUnitario = evento.Precio,
                    EntradasDisponibles = evento.EntradasDisponibles,
                    Items = grupo.Select(i => new CarritoItemDto
                    {
                        Id = i.Id,
                        Asiento = i.CodigoAsiento(),
                        YaVendido = ocupados.Contains((i.Fila, i.Numero))
                    }).ToList()
                };

                // Aviso informativo: la validacion definitiva se hace al confirmar, dentro de la transaccion
                eventoCarrito.Aviso = ObtenerAviso(evento, eventoCarrito.Items.Count);
                eventoCarrito.Disponible = eventoCarrito.Aviso is null;
                if (eventoCarrito.Disponible && eventoCarrito.Items.Any(i => i.YaVendido))
                {
                    eventoCarrito.Aviso = "Algunos asientos ya fueron vendidos a otra persona. Quítelos del carrito.";
                }

                carrito.Eventos.Add(eventoCarrito);
            }

            return carrito;
        }

        public async Task<Respuesta<CarritoDto>> AgregarAsync(int idUsuario, AgregarCarritoDto peticion, CancellationToken cancellationToken = default)
        {
            var codigos = peticion.Asientos
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Trim().ToUpperInvariant())
                .Distinct()
                .ToList();

            if (codigos.Count == 0)
            {
                return RespuestaFactory.Error<CarritoDto>("Debe seleccionar al menos un asiento.");
            }

            var evento = await _eventoRepository.GetByIdAsync(peticion.IdEvento, cancellationToken);
            if (evento is null || !evento.Activo)
            {
                return RespuestaFactory.Error<CarritoDto>("El evento no existe.", 404);
            }

            if (!evento.PuedeVenderse(_reloj.Ahora))
            {
                return RespuestaFactory.Error<CarritoDto>(evento.EstaAgotado() ? "El evento está agotado." : "El evento ya se realizó.");
            }

            var nuevos = new List<CarritoItem>();
            foreach (var codigo in codigos)
            {
                if (!Ticket.TryParseCodigoAsiento(codigo, out var fila, out var numero) || !evento.ExisteAsiento(fila, numero))
                {
                    return RespuestaFactory.Error<CarritoDto>($"El asiento {codigo} no existe en este evento.");
                }

                nuevos.Add(new CarritoItem { FkUsuario = idUsuario, FkEvento = evento.Id, Fila = fila, Numero = numero, FechaAgregado = _reloj.Ahora });
            }

            var ocupados = await _ticketRepository.ObtenerAsientosOcupadosAsync(evento.Id, cancellationToken);
            var vendidos = nuevos.Where(n => ocupados.Contains((n.Fila, n.Numero))).Select(n => n.CodigoAsiento()).ToList();
            if (vendidos.Count > 0)
            {
                return RespuestaFactory.Error<CarritoDto>($"Estos asientos ya fueron vendidos: {string.Join(", ", vendidos)}.", 409);
            }

            var enCarrito = await _carritoRepository.ObtenerAsientosEnCarritoAsync(idUsuario, evento.Id, cancellationToken);
            nuevos = nuevos.Where(n => !enCarrito.Contains((n.Fila, n.Numero))).ToList();
            if (nuevos.Count == 0)
            {
                return RespuestaFactory.Error<CarritoDto>("Esos asientos ya están en su carrito.");
            }

            if (enCarrito.Count + nuevos.Count > CarritoItem.MaximoAsientosPorEvento)
            {
                return RespuestaFactory.Error<CarritoDto>($"Puede tener como máximo {CarritoItem.MaximoAsientosPorEvento} asientos por evento en el carrito.");
            }

            if (!await _carritoRepository.AgregarVariosAsync(nuevos, cancellationToken))
            {
                return RespuestaFactory.Error<CarritoDto>("Esos asientos ya están en su carrito.", 409);
            }

            return new Respuesta<CarritoDto>
            {
                Mensaje = nuevos.Count == 1 ? "Se agregó 1 entrada al carrito." : $"Se agregaron {nuevos.Count} entradas al carrito.",
                Dato = await ObtenerAsync(idUsuario, cancellationToken)
            };
        }

        public async Task<Respuesta<CarritoDto>> QuitarAsync(int idUsuario, int idItem, CancellationToken cancellationToken = default)
        {
            if (!await _carritoRepository.EliminarItemAsync(idUsuario, idItem, cancellationToken))
            {
                return RespuestaFactory.Error<CarritoDto>("La entrada no está en su carrito.", 404);
            }

            return new Respuesta<CarritoDto> { Mensaje = "Entrada quitada del carrito.", Dato = await ObtenerAsync(idUsuario, cancellationToken) };
        }

        public async Task<Respuesta<CarritoDto>> VaciarAsync(int idUsuario, CancellationToken cancellationToken = default)
        {
            await _carritoRepository.VaciarAsync(idUsuario, cancellationToken);
            return new Respuesta<CarritoDto> { Mensaje = "Carrito vaciado.", Dato = new CarritoDto() };
        }

        public async Task<Respuesta<OrdenDto>> ConfirmarAsync(int idUsuario, CancellationToken cancellationToken = default)
        {
            var items = await _carritoRepository.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
            if (items.Count == 0)
            {
                return RespuestaFactory.Error<OrdenDto>("Su carrito está vacío.");
            }

            var ahora = _reloj.Ahora;
            var orden = new Orden { FkUsuario = idUsuario, FechaOrden = ahora };

            // 1) Se valida la disponibilidad de TODAS las entradas del carrito antes de procesar la orden
            foreach (var grupo in items.GroupBy(i => i.FkEvento))
            {
                var evento = grupo.First().FkEventoNavigation;
                var aviso = ObtenerAviso(evento, grupo.Count());
                if (aviso is not null)
                {
                    return RespuestaFactory.Error<OrdenDto>($"{evento.Nombre}: {aviso}", 409);
                }

                var ocupados = await _ticketRepository.ObtenerAsientosOcupadosAsync(evento.Id, cancellationToken);
                var vendidos = grupo.Where(i => ocupados.Contains((i.Fila, i.Numero))).Select(i => i.CodigoAsiento()).ToList();
                if (vendidos.Count > 0)
                {
                    return RespuestaFactory.Error<OrdenDto>($"{evento.Nombre}: los asientos {string.Join(", ", vendidos)} ya fueron vendidos. Quítelos del carrito.", 409);
                }

                var detalle = new DetalleOrden { FkEvento = evento.Id, PrecioUnitario = evento.Precio };
                foreach (var item in grupo)
                {
                    // Cada entrada genera un Ticket con identificador unico
                    detalle.Tickets.Add(new Ticket { Codigo = Guid.NewGuid(), FkEvento = evento.Id, Fila = item.Fila, Numero = item.Numero });
                }
                detalle.CalcularSubtotal();
                orden.Detalles.Add(detalle);
            }

            orden.CalcularTotal();

            // 2) Validacion y decremento del aforo dentro de una transaccion (evita la sobreventa con compras simultaneas)
            var resultado = await _ordenRepository.ConfirmarCompraAsync(orden, ahora, cancellationToken);

            if (resultado.IdEventoSinCupo is int idSinCupo)
            {
                var nombre = items.First(i => i.FkEvento == idSinCupo).FkEventoNavigation.Nombre;
                return RespuestaFactory.Error<OrdenDto>($"No hay suficientes entradas disponibles para {nombre}. La compra no se realizó.", 409);
            }

            if (resultado.AsientoDuplicado)
            {
                return RespuestaFactory.Error<OrdenDto>("Algunos asientos acaban de ser vendidos a otra persona. La compra no se realizó; revise su carrito.", 409);
            }

            // Se arma el DTO con los eventos que ya estan cargados en los items del carrito
            var eventos = items.Select(i => i.FkEventoNavigation).DistinctBy(e => e.Id).ToDictionary(e => e.Id);
            foreach (var detalle in orden.Detalles)
            {
                detalle.FkEventoNavigation = eventos[detalle.FkEvento];
            }

            return new Respuesta<OrdenDto>
            {
                Mensaje = $"¡Compra realizada! Orden #{resultado.IdOrden} con {orden.Detalles.Sum(d => d.Cantidad)} entrada(s).",
                Dato = _mapper.Map<OrdenDto>(orden)
            };
        }

        /// <summary>
        /// Revisa si un evento del carrito todavia se puede comprar.
        /// </summary>
        /// <returns>Mensaje para el usuario, o null si se puede comprar.</returns>
        private string? ObtenerAviso(Evento evento, int cantidad)
        {
            if (!evento.Activo)
            {
                return "El evento ya no está disponible.";
            }

            if (!evento.EsProximo(_reloj.Ahora))
            {
                return "El evento ya se realizó.";
            }

            if (evento.EntradasDisponibles < cantidad)
            {
                return evento.EntradasDisponibles == 0
                    ? "El evento está agotado."
                    : $"Solo quedan {evento.EntradasDisponibles} entradas disponibles.";
            }

            return null;
        }
    }
}
