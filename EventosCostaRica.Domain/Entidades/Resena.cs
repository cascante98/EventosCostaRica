namespace EventosCostaRica.Domain;

// Estados de moderacion de una resenna
public static class EstadoResena
{
    public const string Pendiente = "Pendiente";
    public const string Aprobada = "Aprobada";
    public const string Rechazada = "Rechazada";

    public static readonly string[] Todos = [Pendiente, Aprobada, Rechazada];
}

// Resenna de un asistente. Solo es visible publicamente cuando un Administrador la aprueba
public class Resena
{
    public const int CalificacionMinima = 1;
    public const int CalificacionMaxima = 5;

    public int Id { get; set; }

    public int FkEvento { get; set; }

    public int FkUsuario { get; set; }

    public int Calificacion { get; set; }

    public string Comentario { get; set; } = null!;

    public string Estado { get; set; } = EstadoResena.Pendiente;

    public DateTime Fecha { get; set; }

    public DateTime? FechaModeracion { get; set; }

    public virtual Evento FkEventoNavigation { get; set; } = null!;

    public virtual Usuario FkUsuarioNavigation { get; set; } = null!;

    public bool ValidarReglaNegocioCalificacion()
    {
        return Calificacion is >= CalificacionMinima and <= CalificacionMaxima;
    }

    public bool EsVisible()
    {
        return Estado == EstadoResena.Aprobada;
    }

    /// <summary>
    /// Aprueba o rechaza la resenna (moderacion del Administrador).
    /// </summary>
    public void Moderar(bool aprobar, DateTime ahora)
    {
        Estado = aprobar ? EstadoResena.Aprobada : EstadoResena.Rechazada;
        FechaModeracion = ahora;
    }
}
