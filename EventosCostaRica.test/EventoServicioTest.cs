using Moq;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.test
{
    public class EventoServicioTest
    {
        private readonly Mock<IEventoRepository> _eventos = new();
        private readonly Mock<ITicketRepository> _tickets = new();
        private readonly Mock<ICarritoRepository> _carrito = new();
        private readonly EventoServicio _servicio;

        public EventoServicioTest()
        {
            _servicio = new EventoServicio(_eventos.Object, _tickets.Object, _carrito.Object, MapperFactory.Crear(), new RelojFijo());
            _eventos.Setup(e => e.ObtenerIdsImagenesAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<int, List<int>>());
        }

        private static EventoDto Dto() => new()
        {
            Nombre = "Nuevo",
            Descripcion = "Descripcion",
            Categoria = "Taller",
            Lugar = "Sala 1",
            FechaEvento = RelojFijo.Hoy.AddDays(20),
            Precio = 5000,
            Filas = 5,
            AsientosPorFila = 6,
            Activo = true
        };

        private static List<ImagenSubidaDto> Imagenes(int cantidad, string tipo = "image/png") =>
            Enumerable.Range(1, cantidad).Select(i => new ImagenSubidaDto { NombreArchivo = $"img{i}.png", TipoContenido = tipo, Contenido = [1, 2, 3] }).ToList();

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(7)]
        public async Task Crear_SinEntreTresYSeisImagenes_Rechaza(int cantidad)
        {
            var resultado = await _servicio.CrearAsync(Dto(), Imagenes(cantidad));

            Assert.False(resultado.EsCorrecto);
            _eventos.Verify(e => e.CreateAsync(It.IsAny<Evento>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Crear_TipoDeArchivoNoPermitido_Rechaza()
        {
            var resultado = await _servicio.CrearAsync(Dto(), Imagenes(3, "application/pdf"));

            Assert.False(resultado.EsCorrecto);
        }

        [Fact]
        public async Task Crear_Valido_GeneraCodigoAforoEImagenesEnBd()
        {
            _eventos.Setup(e => e.ObtenerSiguienteConsecutivoAsync(It.IsAny<CancellationToken>())).ReturnsAsync(12);
            _eventos.Setup(e => e.CreateAsync(It.IsAny<Evento>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var resultado = await _servicio.CrearAsync(Dto(), Imagenes(3));

            Assert.True(resultado.EsCorrecto);
            _eventos.Verify(e => e.CreateAsync(It.Is<Evento>(x =>
                x.Codigo == "EVT-0012"
                && x.EntradasDisponibles == 30
                && x.Imagenes.Count == 3
                && x.Imagenes.First().Orden == 1), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Crear_FechaPasada_Rechaza()
        {
            var dto = Dto();
            dto.FechaEvento = RelojFijo.Hoy.AddDays(-1);

            var resultado = await _servicio.CrearAsync(dto, Imagenes(3));

            Assert.False(resultado.EsCorrecto);
        }

        [Fact]
        public async Task Crear_CategoriaInvalida_Rechaza()
        {
            var dto = Dto();
            dto.Categoria = "Fiesta";

            var resultado = await _servicio.CrearAsync(dto, Imagenes(3));

            Assert.False(resultado.EsCorrecto);
        }

        [Fact]
        public async Task Actualizar_ReducirSalaConVentas_Rechaza()
        {
            _eventos.Setup(e => e.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Datos.Evento(filas: 10, asientos: 10));
            _eventos.Setup(e => e.ContarVendidasAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(5);
            var dto = Dto();
            dto.Id = 1;

            var resultado = await _servicio.ActualizarAsync(dto, []);

            Assert.False(resultado.EsCorrecto);
            _eventos.Verify(e => e.UpdateAsync(It.IsAny<Evento>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Actualizar_AmpliarSala_RecalculaDisponibles()
        {
            _eventos.Setup(e => e.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Datos.Evento(filas: 5, asientos: 6));
            _eventos.Setup(e => e.ContarVendidasAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(10);
            _eventos.Setup(e => e.UpdateAsync(It.IsAny<Evento>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var dto = Dto();
            dto.Id = 1;
            dto.Filas = 10;

            var resultado = await _servicio.ActualizarAsync(dto, []);

            Assert.True(resultado.EsCorrecto);
            _eventos.Verify(e => e.UpdateAsync(It.Is<Evento>(x => x.EntradasDisponibles == 50 && x.Codigo == "EVT-0001"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Eliminar_ConVentas_Rechaza()
        {
            _eventos.Setup(e => e.TieneVentasAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var resultado = await _servicio.EliminarAsync(1);

            Assert.False(resultado.EsCorrecto);
            _eventos.Verify(e => e.DeleteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
