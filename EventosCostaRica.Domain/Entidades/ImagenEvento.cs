namespace EventosCostaRica.Domain;

// Imagen de un evento guardada en la base de datos (varbinary), no en disco ni como URL externa
public class ImagenEvento
{
    public const int MinimoPorEvento = 3;
    public const int MaximoPorEvento = 6;
    public const int TamannoMaximoBytes = 2 * 1024 * 1024; // 2 MB

    public static readonly string[] TiposPermitidos = ["image/jpeg", "image/png", "image/webp", "image/gif", "image/svg+xml"];

    public int Id { get; set; }

    public int FkEvento { get; set; }

    public byte[] Contenido { get; set; } = null!;

    public string TipoContenido { get; set; } = null!;

    public string NombreArchivo { get; set; } = null!;

    // Orden de despliegue; la imagen 1 es la portada
    public int Orden { get; set; }

    public virtual Evento FkEventoNavigation { get; set; } = null!;

    public static bool EsTipoPermitido(string? tipo)
    {
        return TiposPermitidos.Contains(tipo);
    }

    public static bool EsTamannoValido(long bytes)
    {
        return bytes > 0 && bytes <= TamannoMaximoBytes;
    }
}
