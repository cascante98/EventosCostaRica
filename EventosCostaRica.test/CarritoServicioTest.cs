using Moq;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.test
{
    public class CarritoServicioTest
    {
        private const int IdUsuario = 7;

        private readonly Mock<ICarritoRepository> _carrito = new();
        private readonly Mock<IEventoRepository> _eventos = new();
        private readonly Mock<ITicketRepository> _tickets = new();
        private readonly Mock<IOrdenRepository> _ordenes = new();
        private readonly CarritoServicio _servicio;

        public CarritoServicioTest()
        {
            _servicio = new CarritoServicio(_carrito.Object, _eventos.Object, _tickets.Object, _ordenes.Object, MapperFactory.Crear(), new RelojFijo());

            _tickets.Setup(t => t.ObtenerAsientosOcupadosAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<(int, int)>());
            _carrito.Setup(c => c.ObtenerAsientosEnCarritoAsync(IdUsuario, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<(int, int)>());
            _carrito.Setup(c => c.ObtenerPorUsuarioAsync(IdUsuario, It.IsAny<CancellationToken>())).ReturnsAsync(new List<CarritoItem>());
        }

        private static CarritoItem Item(Evento evento, string asiento)
        {
            Ticket.TryParseCodigoAsiento(asiento, out var fila, out var numero);
            return new CarritoItem { FkUsuario = IdUsuario, FkEvento = evento.Id, FkEventoNavigation = evento, Fila = fila, Numero = numero };
        }

        // ---------- Agregar al carrito ----------

        [Fact]
        public async Task Agregar_AsientosValidos_LosGuardaSinTocarElAforo()
        {
            var evento = Datos.Evento();
            _eventos.Setup(e => e.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(evento);
            _carrito.Setup(c => c.AgregarVariosAsync(It.IsAny<List<CarritoItem>>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var resultado = await _servicio.AgregarAsync(IdUsuario, new AgregarCarritoDto { IdEvento = 1, Asientos = ["a1", "A2", "A1"] });

            Assert.True(resultado.EsCorrecto);
            _carrito.Verify(c => c.AgregarVariosAsync(It.Is<List<CarritoItem>>(l => l.Count == 2), It.IsAny<CancellationToken>()), Times.Once);
            Assert.Equal(100, evento.EntradasDisponibles); // Agregar al carrito NO descuenta aforo
            _ordenes.Verify(o => o.ConfirmarCompraAsync(It.IsAny<Orden>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Agregar_AsientoYaVendido_Rechaza()
        {
            _eventos.Setup(e => e.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Datos.Evento());
            _tickets.Setup(t => t.ObtenerAsientosOcupadosAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<(int, int)> { (1, 1) });

            var resultado = await _servicio.AgregarAsync(IdUsuario, new AgregarCarritoDto { IdEvento = 1, Asientos = ["A1"] });

            Assert.False(resultado.EsCorrecto);
            Assert.Equal(409, resultado.Codigo);
        }

        [Fact]
        public async Task Agregar_AsientoFueraDelMapa_Rechaza()
        {
            _eventos.Setup(e => e.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Datos.Evento(filas: 2, asientos: 2));

            var resultado = await _servicio.AgregarAsync(IdUsuario, new AgregarCarritoDto { IdEvento = 1, Asientos = ["C1"] });

            Assert.False(resultado.EsCorrecto);
        }

        [Fact]
        public async Task Agregar_EventoAgotado_Rechaza()
        {
            _eventos.Setup(e => e.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Datos.Evento(disponibles: 0));

            var resultado = await _servicio.AgregarAsync(IdUsuario, new AgregarCarritoDto { IdEvento = 1, Asientos = ["A1"] });

            Assert.False(resultado.EsCorrecto);
            Assert.Equal("El evento está agotado.", resultado.Mensaje);
        }

        [Fact]
        public async Task Agregar_MasDeDiezPorEvento_Rechaza()
        {
            _eventos.Setup(e => e.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Datos.Evento());
            _carrito.Setup(c => c.ObtenerAsientosEnCarritoAsync(IdUsuario, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Enumerable.Range(1, 9).Select(n => (1, n)).ToHashSet());

            var resultado = await _servicio.AgregarAsync(IdUsuario, new AgregarCarritoDto { IdEvento = 1, Asientos = ["B1", "B2"] });

            Assert.False(resultado.EsCorrecto);
        }

        // ---------- Confirmar compra ----------

        [Fact]
        public async Task Confirmar_CarritoVacio_Rechaza()
        {
            var resultado = await _servicio.ConfirmarAsync(IdUsuario);

            Assert.False(resultado.EsCorrecto);
            _ordenes.Verify(o => o.ConfirmarCompraAsync(It.IsAny<Orden>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Confirmar_VariosEventos_ArmaOrdenConDetallesYTicketsUnicos()
        {
            var jazz = Datos.Evento(1);
            var taller = Datos.Evento(2);
            taller.Precio = 5000;
            _carrito.Setup(c => c.ObtenerPorUsuarioAsync(IdUsuario, It.IsAny<CancellationToken>()))
                .ReturnsAsync([Item(jazz, "A1"), Item(jazz, "A2"), Item(taller, "C3")]);

            Orden? ordenEnviada = null;
            _ordenes.Setup(o => o.ConfirmarCompraAsync(It.IsAny<Orden>(), RelojFijo.Hoy, It.IsAny<CancellationToken>()))
                .Callback<Orden, DateTime, CancellationToken>((orden, _, _) => ordenEnviada = orden)
                .ReturnsAsync(ResultadoConfirmacion.Correcto(55));

            var resultado = await _servicio.ConfirmarAsync(IdUsuario);

            Assert.True(resultado.EsCorrecto);
            Assert.NotNull(ordenEnviada);
            Assert.Equal(2, ordenEnviada!.Detalles.Count);
            Assert.Equal(25000, ordenEnviada.Total); // 2 x 10.000 + 1 x 5.000
            var tickets = ordenEnviada.Detalles.SelectMany(d => d.Tickets).ToList();
            Assert.Equal(3, tickets.Count);
            Assert.Equal(3, tickets.Select(t => t.Codigo).Distinct().Count()); // Identificador unico por entrada
            Assert.Equal(3, resultado.Dato!.CantidadEntradas);
        }

        [Fact]
        public async Task Confirmar_SinCupoEnLaTransaccion_RechazaYNotifica()
        {
            var evento = Datos.Evento(1);
            _carrito.Setup(c => c.ObtenerPorUsuarioAsync(IdUsuario, It.IsAny<CancellationToken>())).ReturnsAsync([Item(evento, "A1")]);
            // Otro asociado compro las ultimas entradas justo antes: el UPDATE condicional no afecta filas
            _ordenes.Setup(o => o.ConfirmarCompraAsync(It.IsAny<Orden>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultadoConfirmacion.SinCupo(1));

            var resultado = await _servicio.ConfirmarAsync(IdUsuario);

            Assert.False(resultado.EsCorrecto);
            Assert.Equal(409, resultado.Codigo);
            Assert.Contains("No hay suficientes entradas", resultado.Mensaje);
        }

        [Fact]
        public async Task Confirmar_AsientoVendidoAlMismoTiempo_Rechaza()
        {
            var evento = Datos.Evento(1);
            _carrito.Setup(c => c.ObtenerPorUsuarioAsync(IdUsuario, It.IsAny<CancellationToken>())).ReturnsAsync([Item(evento, "A1")]);
            _ordenes.Setup(o => o.ConfirmarCompraAsync(It.IsAny<Orden>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultadoConfirmacion.Duplicado());

            var resultado = await _servicio.ConfirmarAsync(IdUsuario);

            Assert.False(resultado.EsCorrecto);
            Assert.Equal(409, resultado.Codigo);
        }

        [Fact]
        public async Task Confirmar_CupoInsuficienteAntesDeLaTransaccion_NoLlamaAlRepositorio()
        {
            var evento = Datos.Evento(1, disponibles: 1);
            _carrito.Setup(c => c.ObtenerPorUsuarioAsync(IdUsuario, It.IsAny<CancellationToken>()))
                .ReturnsAsync([Item(evento, "A1"), Item(evento, "A2")]);

            var resultado = await _servicio.ConfirmarAsync(IdUsuario);

            Assert.False(resultado.EsCorrecto);
            Assert.Contains("Solo quedan 1", resultado.Mensaje);
            _ordenes.Verify(o => o.ConfirmarCompraAsync(It.IsAny<Orden>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
