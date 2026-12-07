using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using EventosCostaRica.Application.Dtos;

namespace EventosCostaRica.Application.Seguridad
{
    public interface IGeneradorToken
    {
        /// <summary>Genera un JWT firmado con el id, usuario y rol.</summary>
        TokenDto Generar(int idUsuario, string nombreUsuario, string rol);
    }

    // Genera tokens JWT firmados con HMAC-SHA256. La Web MVC lo usa para que el JavaScript del navegador
    // pueda llamar a la API interna con el encabezado Authorization: Bearer {token}
    public class GeneradorToken : IGeneradorToken
    {
        private readonly ConfiguracionJwt _configuracion;

        public GeneradorToken(IOptions<ConfiguracionJwt> configuracion)
        {
            _configuracion = configuracion.Value;
        }

        public TokenDto Generar(int idUsuario, string nombreUsuario, string rol)
        {
            var expira = DateTime.UtcNow.AddMinutes(_configuracion.MinutosExpiracion);
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, idUsuario.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, idUsuario.ToString()),
                new Claim(ClaimTypes.Name, nombreUsuario),
                new Claim(ClaimTypes.Role, rol)
            };

            var llave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuracion.Clave));
            var token = new JwtSecurityToken(
                issuer: _configuracion.Emisor,
                audience: _configuracion.Audiencia,
                claims: claims,
                expires: expira,
                signingCredentials: new SigningCredentials(llave, SecurityAlgorithms.HmacSha256));

            return new TokenDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                Expira = expira,
                NombreUsuario = nombreUsuario,
                Rol = rol
            };
        }
    }
}
