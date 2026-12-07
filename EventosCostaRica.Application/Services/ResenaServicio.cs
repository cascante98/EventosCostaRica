using AutoMapper;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.Application.Services
{
    public class ResenaServicio : IResenaServicio
    {
        private readonly IResenaRepository _resenaRepository;
        private readonly IEventoRepository _eventoRepository;
        private readonly ITicketRepository _ticketRepository;
        private readonly IMapper _mapper;
        private readonly IReloj _reloj;

        public ResenaServicio(IResenaRepository resenaRepository, IEventoRepository eventoRepository,
            ITicketRepository ticketRepository, IMapper mapper, IReloj reloj)
        {
            _resenaRepository = resenaRepository;
            _eventoRepository = eventoRepository;
            _ticketRepository = ticketRepository;
            _mapper = mapper;
            _reloj = reloj;
        }

        public async Task<List<ResenaDto>> ObtenerAprobadasAsync(int idEvento, CancellationToken cancellationToken = default)
        {
            return _mapper.Map<List<ResenaDto>>(await _resenaRepository.ObtenerAprobadasPorEventoAsync(idEvento, cancellationToken));
        }

        public async Task<List<ResenaDto>> ObtenerParaModerarAsync(string? estado, CancellationToken cancellationToken = default)
        {
            return _mapper.Map<List<ResenaDto>>(await _resenaRepository.ObtenerPorEstadoAsync(estado, cancellationToken));
        }

        public async Task<PermisoResenaDto> VerificarPermisoAsync(int idUsuario, int idEvento, CancellationToken cancellationToken = default)
        {
            var evento = await _eventoRepository.GetByIdAsync(idEvento, cancellationToken);
            if (evento is null)
            {
                return Denegar("El evento no existe.");
            }

            // Solo opinan quienes asistieron: el evento ya ocurrio y el usuario compro entrada
            if (!evento.YaOcurrio(_reloj.Ahora))
            {
                return Denegar("Podrá dejar su reseña cuando el evento se haya realizado.");
            }

            if (!await _ticketRepository.UsuarioTieneTicketAsync(idUsuario, idEvento, cancellationToken))
            {
                return Denegar("Solo los asistentes que compraron entrada pueden dejar una reseña.");
            }

            if (await _resenaRepository.ExisteAsync(idUsuario, idEvento, cancellationToken))
            {
                return Denegar("Ya escribió una reseña para este evento.");
            }

            return new PermisoResenaDto { Permitido = true };
        }

        public async Task<Respuesta<ResenaDto>> CrearAsync(int idUsuario, CrearResenaDto resena, CancellationToken cancellationToken = default)
        {
            var permiso = await VerificarPermisoAsync(idUsuario, resena.IdEvento, cancellationToken);
            if (!permiso.Permitido)
            {
                return RespuestaFactory.Error<ResenaDto>(permiso.Motivo);
            }

            var entidad = new Resena
            {
                FkEvento = resena.IdEvento,
                FkUsuario = idUsuario,
                Calificacion = resena.Calificacion,
                Comentario = resena.Comentario.Trim(),
                Estado = EstadoResena.Pendiente,
                Fecha = _reloj.Ahora
            };

            if (!entidad.ValidarReglaNegocioCalificacion())
            {
                return RespuestaFactory.Error<ResenaDto>("La calificación debe estar entre 1 y 5 estrellas.");
            }

            if (!await _resenaRepository.CreateAsync(entidad, cancellationToken))
            {
                return RespuestaFactory.Error<ResenaDto>("No se pudo guardar la reseña.", 500);
            }

            return new Respuesta<ResenaDto>
            {
                Mensaje = "¡Gracias! Su reseña se publicará cuando un administrador la apruebe.",
                Dato = _mapper.Map<ResenaDto>(entidad)
            };
        }

        public async Task<Respuesta<ResenaDto>> ModerarAsync(int idResena, bool aprobar, CancellationToken cancellationToken = default)
        {
            var resena = await _resenaRepository.GetByIdAsync(idResena, cancellationToken);
            if (resena is null)
            {
                return RespuestaFactory.Error<ResenaDto>("La reseña no existe.", 404);
            }

            resena.Moderar(aprobar, _reloj.Ahora);
            await _resenaRepository.UpdateAsync(resena, cancellationToken);

            return new Respuesta<ResenaDto>
            {
                Mensaje = aprobar ? "Reseña aprobada: ya es visible en el evento." : "Reseña rechazada.",
                Dato = _mapper.Map<ResenaDto>(resena)
            };
        }

        private static PermisoResenaDto Denegar(string motivo) => new() { Permitido = false, Motivo = motivo };
    }
}
