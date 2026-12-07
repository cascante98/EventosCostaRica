using EventosCostaRica.Domain;

namespace EventosCostaRica.test
{
    public class DominioTest
    {
        [Fact]
        public void Evento_Aforo_EsFilasPorAsientos()
        {
            var evento = Datos.Evento(filas: 4, asientos: 8, disponibles: 6);

            Assert.Equal(32, evento.Aforo());
            Assert.Equal(26, evento.EntradasVendidas());
        }

        [Theory]
        [InlineData(6, true)]   // 6 de 32 = 18.75% -> bajo aforo
        [InlineData(7, false)]  // 7 de 32 = 21.8%
        [InlineData(0, false)]  // agotado no cuenta como "proximo a agotarse"
        public void Evento_TieneBajoAforo_CuandoQuedaVeintePorCientoOMenos(int disponibles, bool esperado)
        {
            Assert.Equal(esperado, Datos.Evento(filas: 4, asientos: 8, disponibles: disponibles).TieneBajoAforo());
        }

        [Fact]
        public void Evento_PuedeVenderse_SoloActivoFuturoYConCupo()
        {
            Assert.True(Datos.Evento().PuedeVenderse(RelojFijo.Hoy));
            Assert.False(Datos.Evento(activo: false).PuedeVenderse(RelojFijo.Hoy));
            Assert.False(Datos.Evento(diasHastaEvento: -1).PuedeVenderse(RelojFijo.Hoy));
            Assert.False(Datos.Evento(disponibles: 0).PuedeVenderse(RelojFijo.Hoy));
        }

        [Fact]
        public void Evento_RecalcularDisponibles_RestaLasVendidas()
        {
            var evento = Datos.Evento(filas: 10, asientos: 10);

            evento.RecalcularDisponibles(30);

            Assert.Equal(70, evento.EntradasDisponibles);
        }

        [Theory]
        [InlineData("A1", 1, 1)]
        [InlineData("b7", 2, 7)]
        [InlineData("Z30", 26, 30)]
        public void Ticket_TryParseCodigoAsiento_Valido(string codigo, int fila, int numero)
        {
            Assert.True(Ticket.TryParseCodigoAsiento(codigo, out var f, out var n));
            Assert.Equal(fila, f);
            Assert.Equal(numero, n);
            Assert.Equal(codigo.ToUpperInvariant(), Ticket.CrearCodigoAsiento(f, n));
        }

        [Theory]
        [InlineData("")]
        [InlineData("1A")]
        [InlineData("A0")]
        [InlineData("AX")]
        public void Ticket_TryParseCodigoAsiento_Invalido(string codigo)
        {
            Assert.False(Ticket.TryParseCodigoAsiento(codigo, out _, out _));
        }

        [Fact]
        public void Orden_CalcularTotal_SumaSubtotalesDeLosDetalles()
        {
            var detalle1 = new DetalleOrden { PrecioUnitario = 5000 };
            detalle1.Tickets.Add(new Ticket());
            detalle1.Tickets.Add(new Ticket());
            detalle1.CalcularSubtotal();
            var detalle2 = new DetalleOrden { PrecioUnitario = 12000 };
            detalle2.Tickets.Add(new Ticket());
            detalle2.CalcularSubtotal();

            var orden = new Orden();
            orden.Detalles.Add(detalle1);
            orden.Detalles.Add(detalle2);
            orden.CalcularTotal();

            Assert.Equal(2, detalle1.Cantidad);
            Assert.Equal(22000, orden.Total);
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        [InlineData(5, true)]
        [InlineData(6, false)]
        public void Resena_Calificacion_EntreUnoYCinco(int calificacion, bool esperado)
        {
            Assert.Equal(esperado, new Resena { Calificacion = calificacion }.ValidarReglaNegocioCalificacion());
        }

        [Fact]
        public void Resena_Moderar_CambiaEstadoYVisibilidad()
        {
            var resena = new Resena();
            Assert.False(resena.EsVisible());

            resena.Moderar(aprobar: true, RelojFijo.Hoy);
            Assert.True(resena.EsVisible());
            Assert.Equal(RelojFijo.Hoy, resena.FechaModeracion);

            resena.Moderar(aprobar: false, RelojFijo.Hoy);
            Assert.Equal(EstadoResena.Rechazada, resena.Estado);
        }

        [Fact]
        public void Usuario_Inactivo_NoPuedeIniciarSesion()
        {
            Assert.False(new Usuario { Activo = false }.PuedeIniciarSesion());
            Assert.True(new Usuario { Activo = true }.PuedeIniciarSesion());
        }
    }
}
