using Microsoft.AspNetCore.Identity;

namespace EventosCostaRica.Domain;

// Usuario de ASP.NET Identity (tabla AspNetUsers). Identity maneja Id (codigo de usuario), UserName,
// Email y PasswordHash (contrasenna encriptada); aqui se agregan los atributos que pide el enunciado
public class Usuario : IdentityUser<int>
{
    public string NombreCompleto { get; set; } = null!;

    public bool Activo { get; set; } = true;

    public DateTime? UltimaConexion { get; set; }

    public DateTime FechaCreacion { get; set; }

    public virtual ICollection<Orden> Ordenes { get; set; } = new List<Orden>();

    public virtual ICollection<Resena> Resenas { get; set; } = new List<Resena>();

    public virtual ICollection<CarritoItem> ItemsCarrito { get; set; } = new List<CarritoItem>();

    /// <summary>
    /// Regla de negocio: un usuario inactivo no puede iniciar sesion.
    /// </summary>
    public bool PuedeIniciarSesion()
    {
        return Activo;
    }

    /// <summary>
    /// Registra la fecha y hora de la ultima conexion.
    /// </summary>
    public void RegistrarConexion(DateTime ahora)
    {
        UltimaConexion = ahora;
    }
}
