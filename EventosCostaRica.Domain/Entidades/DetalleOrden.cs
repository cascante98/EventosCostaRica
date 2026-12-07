namespace EventosCostaRica.Domain;

// Una linea de la orden por cada evento comprado. Guarda el precio del momento de la compra
public class DetalleOrden
{
    public int Id { get; set; }

    public int FkOrden { get; set; }

    public int FkEvento { get; set; }

    public int Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public decimal Subtotal { get; set; }

    public virtual Orden FkOrdenNavigation { get; set; } = null!;

    public virtual Evento FkEventoNavigation { get; set; } = null!;

    public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

    public void CalcularSubtotal()
    {
        Cantidad = Tickets.Count;
        Subtotal = PrecioUnitario * Cantidad;
    }
}
