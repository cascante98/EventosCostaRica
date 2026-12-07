namespace EventosCostaRica.Domain;

// Asiento agregado al carrito. NO reserva el asiento ni descuenta aforo:
// el aforo solo se valida y decrementa al confirmar la compra
public class CarritoItem
{
    public const int MaximoAsientosPorEvento = 10;

    public int Id { get; set; }

    public int FkUsuario { get; set; }

    public int FkEvento { get; set; }

    public int Fila { get; set; }

    public int Numero { get; set; }

    public DateTime FechaAgregado { get; set; }

    public virtual Usuario FkUsuarioNavigation { get; set; } = null!;

    public virtual Evento FkEventoNavigation { get; set; } = null!;

    public string CodigoAsiento()
    {
        return Ticket.CrearCodigoAsiento(Fila, Numero);
    }
}
