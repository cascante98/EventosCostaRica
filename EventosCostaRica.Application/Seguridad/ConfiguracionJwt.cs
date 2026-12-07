namespace EventosCostaRica.Application.Seguridad
{
    // Se llena desde la seccion "Jwt" de appsettings.json (patron Options). La Web y la API usan la misma clave
    public class ConfiguracionJwt
    {
        public const string Seccion = "Jwt";

        public string Clave { get; set; } = string.Empty;

        public string Emisor { get; set; } = string.Empty;

        public string Audiencia { get; set; } = string.Empty;

        public int MinutosExpiracion { get; set; } = 120;
    }
}
