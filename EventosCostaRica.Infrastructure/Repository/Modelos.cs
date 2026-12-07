using EventosCostaRica.Domain;

namespace EventosCostaRica.Infrastructure.Repository;

// Resultado de confirmar una compra dentro de la transaccion
public record ResultadoConfirmacion(bool Exito, int IdOrden, int? IdEventoSinCupo, bool AsientoDuplicado)
{
    public static ResultadoConfirmacion Correcto(int idOrden) => new(true, idOrden, null, false);

    public static ResultadoConfirmacion SinCupo(int idEvento) => new(false, 0, idEvento, false);

    public static ResultadoConfirmacion Duplicado() => new(false, 0, null, true);
}

// Usuario junto con su rol de Identity
public record UsuarioConRol(Usuario Usuario, string Rol);

// Datos crudos del dashboard; el servicio los convierte en DTOs
public record VentaDiaria(DateTime Dia, int Entradas, decimal Ingresos);

public record IngresoEvento(string Evento, int Entradas, decimal Ingresos);

public record EstadisticasDashboard(
    int UsuariosActivos,
    int UsuariosInactivos,
    int EventosEnCartelera,
    int EventosProximos,
    List<Evento> EventosBajoAforo,
    List<VentaDiaria> VentasUltimaSemana,
    List<IngresoEvento> IngresosPorEvento);
