using Moq;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.test
{
    public class ResenaServicioTest
    {
        private const int IdUsuario = 3;

        private readonly Mock<IResenaRepository> _resenas = new();
        private readonly Mock<IEventoRepository> _eventos = new();
        private readonly Mock<ITicketRepository> _tickets = new();
        private readonly ResenaServicio _servicio;

        public ResenaServicioTest()
        {
            _servicio = new ResenaServicio(_resenas.Object, _eventos.Object, _tickets.Object, MapperFactory.Crear(), new RelojFijo());
        }

        private void EventoRealizadoConTicket()
        {
            _eventos.Setup(e => e.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Datos.Evento(diasHastaEvento: -5));
            _tickets.Setup(t => t.UsuarioTieneTicketAsync(IdUsuario, 1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _resenas.Setup(r => r.ExisteAsync(IdUsuario, 1, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        }

        [Fact]
        public async Task Permiso_EventoFuturo_Denegado()
        {
            _eventos.Setup(e => e.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Datos.Evento(diasHastaEvento: 5));

            Assert.False((await _servicio.VerificarPermisoAsync(IdUsuario, 1)).Permitido);
        }

        [Fact]
        public async Task Permiso_SinTicket_Denegado()
        {
            EventoRealizadoConTicket();
            _tickets.Setup(t => t.UsuarioTieneTicketAsync(IdUsuario, 1, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var permiso = await _servicio.VerificarPermisoAsync(IdUsuario, 1);

            Assert.False(permiso.Permitido);
            Assert.Contains("compraron entrada", permiso.Motivo);
        }

        [Fact]
        public async Task Permiso_YaTieneResena_Denegado()
        {
            EventoRealizadoConTicket();
            _resenas.Setup(r => r.ExisteAsync(IdUsuario, 1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.False((await _servicio.VerificarPermisoAsync(IdUsuario, 1)).Permitido);
        }

        [Fact]
        public async Task Crear_AsistenteValido_QuedaPendienteDeModeracion()
        {
            EventoRealizadoConTicket();
            _resenas.Setup(r => r.CreateAsync(It.IsAny<Resena>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var resultado = await _servicio.CrearAsync(IdUsuario, new CrearResenaDto { IdEvento = 1, Calificacion = 5, Comentario = "  Excelente evento  " });

            Assert.True(resultado.EsCorrecto);
            _resenas.Verify(r => r.CreateAsync(It.Is<Resena>(x => x.Estado == EstadoResena.Pendiente && x.Comentario == "Excelente evento"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Moderar_Aprobar_CambiaEstadoAAprobada()
        {
            var resena = new Resena { Id = 9, FkEvento = 1, Estado = EstadoResena.Pendiente, Comentario = "Bien" };
            _resenas.Setup(r => r.GetByIdAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync(resena);
            _resenas.Setup(r => r.UpdateAsync(It.IsAny<Resena>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var resultado = await _servicio.ModerarAsync(9, aprobar: true);

            Assert.True(resultado.EsCorrecto);
            Assert.Equal(EstadoResena.Aprobada, resultado.Dato!.Estado);
            _resenas.Verify(r => r.UpdateAsync(It.Is<Resena>(x => x.Estado == EstadoResena.Aprobada), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Moderar_NoExiste_Error404()
        {
            var resultado = await _servicio.ModerarAsync(99, aprobar: false);

            Assert.False(resultado.EsCorrecto);
            Assert.Equal(404, resultado.Codigo);
        }
    }
}
