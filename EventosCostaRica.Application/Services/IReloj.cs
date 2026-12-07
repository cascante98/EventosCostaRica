namespace EventosCostaRica.Application.Services
{
    // Abstraccion de la hora actual: permite probar reglas que dependen de "ahora" (eventos futuros, resennas)
    public interface IReloj
    {
        DateTime Ahora { get; }
    }

    public class RelojSistema : IReloj
    {
        public DateTime Ahora => DateTime.Now;
    }
}
