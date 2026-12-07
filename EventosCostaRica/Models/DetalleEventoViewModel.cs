using EventosCostaRica.Application.Dtos;

namespace EventosCostaRica.Models
{
    public class DetalleEventoViewModel
    {
        public EventoDto Evento { get; set; } = null!;

        public List<ResenaDto> Resenas { get; set; } = new();

        public double PromedioCalificacion => Resenas.Count == 0 ? 0 : Resenas.Average(r => r.Calificacion);
    }
}
