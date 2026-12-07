namespace EventosCostaRica.Domain;

// Encabezado de una compra (historial de ordenes)
public class Orden
{
    public int Id { get; set; }

    public int FkUsuario { get; set; }

    public DateTime FechaOrden { get; set; }

    public decimal Total { get; set; }

    public virtual Usuario FkUsuarioNavigation { get; set; } = null!;

    public virtual ICollection<DetalleOrden> Detalles { get; set; } = new List<DetalleOrden>();

    /// <summary>
    /// El total de la orden es la suma de los subtotales de sus detalles.
    /// </summary>
    public void CalcularTotal()
    {
        Total = Detalles.Sum(d => d.Subtotal);
    }
}
