namespace EventosCostaRica.Domain;

// Cada entrada comprada genera un Ticket con identificador unico (Guid), asociado a su detalle de orden.
// FkEvento se repite aqui (desnormalizacion controlada) para poder crear el indice unico (Evento, Fila, Numero)
// que impide vender el mismo asiento dos veces
public class Ticket
{
    public int Id { get; set; }

    public Guid Codigo { get; set; }

    public int FkDetalleOrden { get; set; }

    public int FkEvento { get; set; }

    // Fila 1 = A, 2 = B...
    public int Fila { get; set; }

    public int Numero { get; set; }

    public virtual DetalleOrden FkDetalleOrdenNavigation { get; set; } = null!;

    public virtual Evento FkEventoNavigation { get; set; } = null!;

    public string CodigoAsiento()
    {
        return CrearCodigoAsiento(Fila, Numero);
    }

    public static string CrearCodigoAsiento(int fila, int numero)
    {
        return $"{(char)('A' + fila - 1)}{numero}";
    }

    /// <summary>
    /// Convierte un codigo como "B7" en fila 2, numero 7.
    /// </summary>
    public static bool TryParseCodigoAsiento(string? codigo, out int fila, out int numero)
    {
        fila = 0;
        numero = 0;
        if (string.IsNullOrWhiteSpace(codigo) || codigo.Length < 2)
        {
            return false;
        }

        var letra = char.ToUpperInvariant(codigo[0]);
        if (letra < 'A' || letra > 'Z' || !int.TryParse(codigo[1..], out numero) || numero <= 0)
        {
            numero = 0;
            return false;
        }

        fila = letra - 'A' + 1;
        return true;
    }
}
