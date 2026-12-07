using Microsoft.AspNetCore.Identity;
using Moq;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.test
{
    public class UsuarioServicioTest
    {
        private readonly Mock<UserManager<Usuario>> _userManager;
        private readonly Mock<IUsuarioRepository> _repositorio = new();
        private readonly UsuarioServicio _servicio;

        public UsuarioServicioTest()
        {
            // UserManager de ASP.NET Identity se simula a partir de su almacen (IUserStore)
            _userManager = new Mock<UserManager<Usuario>>(Mock.Of<IUserStore<Usuario>>(), null!, null!, null!, null!, null!, null!, null!, null!);
            _servicio = new UsuarioServicio(_userManager.Object, _repositorio.Object, MapperFactory.Crear(), new RelojFijo());
        }

        private Usuario Usuario(bool activo) => new() { Id = 5, UserName = "ana", Email = "ana@cr.com", NombreCompleto = "Ana", Activo = activo };

        [Fact]
        public async Task Autenticar_ContrasennaIncorrecta_Error401()
        {
            _userManager.Setup(u => u.FindByNameAsync("ana")).ReturnsAsync(Usuario(true));
            _userManager.Setup(u => u.CheckPasswordAsync(It.IsAny<Usuario>(), "mala")).ReturnsAsync(false);

            var resultado = await _servicio.AutenticarAsync(new LoginDto { NombreUsuario = "ana", Contrasenna = "mala" });

            Assert.False(resultado.EsCorrecto);
            Assert.Equal(401, resultado.Codigo);
        }

        [Fact]
        public async Task Autenticar_UsuarioInactivo_Error403()
        {
            _userManager.Setup(u => u.FindByNameAsync("ana")).ReturnsAsync(Usuario(false));
            _userManager.Setup(u => u.CheckPasswordAsync(It.IsAny<Usuario>(), "Clave123")).ReturnsAsync(true);

            var resultado = await _servicio.AutenticarAsync(new LoginDto { NombreUsuario = "ana", Contrasenna = "Clave123" });

            Assert.False(resultado.EsCorrecto);
            Assert.Equal(403, resultado.Codigo);
            _userManager.Verify(u => u.UpdateAsync(It.IsAny<Usuario>()), Times.Never);
        }

        [Fact]
        public async Task Autenticar_Correcto_RegistraUltimaConexion()
        {
            var usuario = Usuario(true);
            _userManager.Setup(u => u.FindByNameAsync("ana")).ReturnsAsync(usuario);
            _userManager.Setup(u => u.CheckPasswordAsync(usuario, "Clave123")).ReturnsAsync(true);
            _userManager.Setup(u => u.UpdateAsync(usuario)).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(u => u.GetRolesAsync(usuario)).ReturnsAsync([Rol.Asociado]);

            var resultado = await _servicio.AutenticarAsync(new LoginDto { NombreUsuario = "ana", Contrasenna = "Clave123" });

            Assert.True(resultado.EsCorrecto);
            Assert.Equal(Rol.Asociado, resultado.Dato!.Rol);
            Assert.Equal(RelojFijo.Hoy, usuario.UltimaConexion);
        }

        [Fact]
        public async Task Registrar_SiempreCreaAsociado()
        {
            _userManager.Setup(u => u.CreateAsync(It.IsAny<Usuario>(), "Clave123")).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(u => u.AddToRoleAsync(It.IsAny<Usuario>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);

            var resultado = await _servicio.RegistrarAsync(new RegistroDto
            {
                NombreUsuario = "nuevo", NombreCompleto = "Nuevo Asociado", Correo = "nuevo@cr.com",
                Contrasenna = "Clave123", ConfirmarContrasenna = "Clave123"
            });

            Assert.True(resultado.EsCorrecto);
            _userManager.Verify(u => u.AddToRoleAsync(It.IsAny<Usuario>(), Rol.Asociado), Times.Once);
            _userManager.Verify(u => u.AddToRoleAsync(It.IsAny<Usuario>(), Rol.Administrador), Times.Never);
        }

        [Fact]
        public async Task Eliminar_ConCompras_Rechaza()
        {
            _userManager.Setup(u => u.FindByIdAsync("5")).ReturnsAsync(Usuario(true));
            _repositorio.Setup(r => r.TieneOrdenesAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var resultado = await _servicio.EliminarAsync(5, idUsuarioActual: 1);

            Assert.False(resultado.EsCorrecto);
            Assert.Equal(409, resultado.Codigo);
            _userManager.Verify(u => u.DeleteAsync(It.IsAny<Usuario>()), Times.Never);
        }

        [Fact]
        public async Task CambiarEstado_InactivarseASiMismo_Rechaza()
        {
            var resultado = await _servicio.CambiarEstadoAsync(1, activo: false, idUsuarioActual: 1);

            Assert.False(resultado.EsCorrecto);
        }
    }
}
