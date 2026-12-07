namespace EventosCostaRica.Domain;

// Roles de ASP.NET Identity. Se usan constantes para evitar "strings magicos" repetidos en el sistema
public static class Rol
{
    public const string Administrador = "Administrador";
    public const string Asociado = "Asociado";

    public static readonly string[] Todos = [Administrador, Asociado];

    public static bool EsValido(string? rol)
    {
        return Todos.Contains(rol);
    }
}
