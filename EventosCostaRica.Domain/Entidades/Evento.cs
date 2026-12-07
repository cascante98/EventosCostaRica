namespace EventosCostaRica.Domain;

public class Evento
{
    // Distribucion por defecto: 10 filas de 10 asientos = aforo de 100 personas
    public const int FilasPorDefecto = 10;
    public const int AsientosPorFilaPorDefecto = 10;
    public const int MaximoFilas = 26; // Las filas se identifican con letras A-Z
    public const int MaximoAsientosPorFila = 30;

    // Un evento esta "proximo a agotarse" cuando le queda este porcentaje del aforo o menos
    public const int PorcentajeBajoAforo = 20;

    public int Id { get; set; }

    // Codigo visible del evento (ej. EVT-0001); es unico
    public string Codigo { get; set; } = null!;

    public string Nombre { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public string Categoria { get; set; } = null!;

    public string Lugar { get; set; } = null!;

    public DateTime FechaEvento { get; set; }

    public decimal Precio { get; set; }

    public int Filas { get; set; } = FilasPorDefecto;

    public int AsientosPorFila { get; set; } = AsientosPorFilaPorDefecto;

    // Cupos restantes. Solo se decrementa al CONFIRMAR una compra, dentro de una transaccion
    public int EntradasDisponibles { get; set; }

    public bool Activo { get; set; } = true;

    public DateTime FechaCreacion { get; set; }

    public virtual ICollection<ImagenEvento> Imagenes { get; set; } = new List<ImagenEvento>();

    public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

    public virtual ICollection<Resena> Resenas { get; set; } = new List<Resena>();

    /// <summary>
    /// Aforo total del evento (filas x asientos por fila).
    /// </summary>
    public int Aforo()
    {
        return Filas * AsientosPorFila;
    }

    public int EntradasVendidas()
    {
        return Aforo() - EntradasDisponibles;
    }

    public bool EstaAgotado()
    {
        return EntradasDisponibles <= 0;
    }

    public bool EsProximo(DateTime ahora)
    {
        return FechaEvento > ahora;
    }

    public bool YaOcurrio(DateTime ahora)
    {
        return FechaEvento <= ahora;
    }

    /// <summary>
    /// Regla de negocio: solo se venden entradas de eventos activos, futuros y con cupo.
    /// </summary>
    public bool PuedeVenderse(DateTime ahora)
    {
        return Activo && EsProximo(ahora) && !EstaAgotado();
    }

    /// <summary>
    /// Regla de negocio: el evento esta proximo a agotarse (le queda el 20% del aforo o menos).
    /// </summary>
    public bool TieneBajoAforo()
    {
        return !EstaAgotado() && EntradasDisponibles * 100 <= Aforo() * PorcentajeBajoAforo;
    }

    public bool ValidarReglaNegocioDistribucion()
    {
        return Filas is > 0 and <= MaximoFilas
            && AsientosPorFila is > 0 and <= MaximoAsientosPorFila;
    }

    public bool ValidarReglaNegocioPrecio()
    {
        return Precio >= 0;
    }

    public bool ValidarReglaNegocioCategoria()
    {
        return Domain.Categoria.EsValida(Categoria);
    }

    public bool ExisteAsiento(int fila, int numero)
    {
        return fila >= 1 && fila <= Filas && numero >= 1 && numero <= AsientosPorFila;
    }

    /// <summary>
    /// Recalcula los cupos disponibles cuando cambia la distribucion de la sala.
    /// </summary>
    /// <param name="vendidas">Entradas ya vendidas.</param>
    public void RecalcularDisponibles(int vendidas)
    {
        EntradasDisponibles = Math.Max(0, Aforo() - vendidas);
    }

    public static string CrearCodigo(int consecutivo)
    {
        return $"EVT-{consecutivo:0000}";
    }
}
