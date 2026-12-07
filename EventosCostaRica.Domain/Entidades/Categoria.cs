namespace EventosCostaRica.Domain;

// Categorias permitidas para un evento
public static class Categoria
{
    public static readonly string[] Todas = ["Concierto", "Taller", "Charla", "Teatro", "Comedia", "Deporte", "Otro"];

    public static bool EsValida(string? categoria)
    {
        return Todas.Contains(categoria);
    }
}
