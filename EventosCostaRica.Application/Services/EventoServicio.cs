using AutoMapper;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.Application.Services
{
    public class EventoServicio : IEventoServicio
    {
        private readonly IEventoRepository _eventoRepository;
        private readonly ITicketRepository _ticketRepository;
        private readonly ICarritoRepository _carritoRepository;
        private readonly IMapper _mapper;
        private readonly IReloj _reloj;

        public EventoServicio(IEventoRepository eventoRepository, ITicketRepository ticketRepository,
            ICarritoRepository carritoRepository, IMapper mapper, IReloj reloj)
        {
            _eventoRepository = eventoRepository;
            _ticketRepository = ticketRepository;
            _carritoRepository = carritoRepository;
            _mapper = mapper;
            _reloj = reloj;
        }

        public async Task<List<EventoDto>> ObtenerCarteleraAsync(string? categoria = null, CancellationToken cancellationToken = default)
        {
            var eventos = await _eventoRepository.ObtenerCarteleraAsync(_reloj.Ahora, categoria, cancellationToken);
            return await MapearConImagenesAsync(eventos, cancellationToken);
        }

        public async Task<List<EventoDto>> ObtenerTodosAsync(CancellationToken cancellationToken = default)
        {
            var eventos = await _eventoRepository.GetAllAsync(cancellationToken);
            return await MapearConImagenesAsync(eventos, cancellationToken);
        }

        public async Task<EventoDto?> ObtenerPorIdAsync(int id, bool soloActivos, CancellationToken cancellationToken = default)
        {
            var evento = await _eventoRepository.GetByIdAsync(id, cancellationToken);
            if (evento is null || (soloActivos && !evento.Activo))
            {
                return null;
            }

            return (await MapearConImagenesAsync([evento], cancellationToken))[0];
        }

        public async Task<MapaAsientosDto?> ObtenerMapaAsientosAsync(int idEvento, int idUsuario, CancellationToken cancellationToken = default)
        {
            var evento = await ObtenerPorIdAsync(idEvento, soloActivos: true, cancellationToken);
            if (evento is null)
            {
                return null;
            }

            var ocupados = await _ticketRepository.ObtenerAsientosOcupadosAsync(idEvento, cancellationToken);
            var enCarrito = await _carritoRepository.ObtenerAsientosEnCarritoAsync(idUsuario, idEvento, cancellationToken);

            var mapa = new MapaAsientosDto { Evento = evento };
            for (var fila = 1; fila <= evento.Filas; fila++)
            {
                var asientosFila = new List<AsientoDto>(evento.AsientosPorFila);
                for (var numero = 1; numero <= evento.AsientosPorFila; numero++)
                {
                    asientosFila.Add(new AsientoDto
                    {
                        Fila = fila,
                        Numero = numero,
                        Codigo = Ticket.CrearCodigoAsiento(fila, numero),
                        Ocupado = ocupados.Contains((fila, numero)),
                        EnCarrito = enCarrito.Contains((fila, numero))
                    });
                }
                mapa.Filas.Add(asientosFila);
            }

            return mapa;
        }

        public async Task<Respuesta<EventoDto>> CrearAsync(EventoDto evento, List<ImagenSubidaDto> imagenes, CancellationToken cancellationToken = default)
        {
            var entidad = _mapper.Map<Evento>(evento);
            entidad.Id = 0;

            if (!entidad.EsProximo(_reloj.Ahora))
            {
                return RespuestaFactory.Error<EventoDto>("La fecha del evento debe ser futura.");
            }

            var error = ValidarReglas(entidad) ?? ValidarImagenes(imagenes, obligatorias: true);
            if (error is not null)
            {
                return RespuestaFactory.Error<EventoDto>(error);
            }

            entidad.Codigo = Evento.CrearCodigo(await _eventoRepository.ObtenerSiguienteConsecutivoAsync(cancellationToken));
            entidad.EntradasDisponibles = entidad.Aforo(); // Recien creado: todo el aforo esta disponible
            entidad.Imagenes = CrearImagenes(imagenes);

            if (!await _eventoRepository.CreateAsync(entidad, cancellationToken))
            {
                return RespuestaFactory.Error<EventoDto>("No se pudo crear el evento.", 500);
            }

            return new Respuesta<EventoDto>
            {
                Mensaje = $"Evento {entidad.Codigo} creado correctamente.",
                Dato = await ObtenerPorIdAsync(entidad.Id, soloActivos: false, cancellationToken)
            };
        }

        public async Task<Respuesta<EventoDto>> ActualizarAsync(EventoDto evento, List<ImagenSubidaDto> imagenes, CancellationToken cancellationToken = default)
        {
            var existente = await _eventoRepository.GetByIdAsync(evento.Id, cancellationToken);
            if (existente is null)
            {
                return RespuestaFactory.Error<EventoDto>("El evento no existe.", 404);
            }

            var entidad = _mapper.Map<Evento>(evento);
            entidad.Codigo = existente.Codigo; // El codigo no cambia

            var error = ValidarReglas(entidad) ?? ValidarImagenes(imagenes, obligatorias: false);
            if (error is not null)
            {
                return RespuestaFactory.Error<EventoDto>(error);
            }

            // No se puede achicar la sala si ya hay entradas vendidas (quedarian asientos vendidos fuera del mapa)
            var vendidas = await _eventoRepository.ContarVendidasAsync(evento.Id, cancellationToken);
            if (vendidas > 0 && (entidad.Filas < existente.Filas || entidad.AsientosPorFila < existente.AsientosPorFila))
            {
                return RespuestaFactory.Error<EventoDto>("No se puede reducir la distribución de asientos de un evento con entradas vendidas.");
            }

            entidad.RecalcularDisponibles(vendidas);

            if (!await _eventoRepository.UpdateAsync(entidad, cancellationToken))
            {
                return RespuestaFactory.Error<EventoDto>("No se pudo actualizar el evento.", 500);
            }

            if (imagenes.Count > 0)
            {
                await _eventoRepository.ReemplazarImagenesAsync(entidad.Id, CrearImagenes(imagenes), cancellationToken);
            }

            return new Respuesta<EventoDto>
            {
                Mensaje = "Evento actualizado correctamente.",
                Dato = await ObtenerPorIdAsync(entidad.Id, soloActivos: false, cancellationToken)
            };
        }

        public async Task<Respuesta<EventoDto>> CambiarEstadoAsync(int id, bool activo, CancellationToken cancellationToken = default)
        {
            var evento = await _eventoRepository.GetByIdAsync(id, cancellationToken);
            if (evento is null)
            {
                return RespuestaFactory.Error<EventoDto>("El evento no existe.", 404);
            }

            evento.Activo = activo;
            await _eventoRepository.UpdateAsync(evento, cancellationToken);

            return new Respuesta<EventoDto>
            {
                Mensaje = activo ? "Evento activado: ya aparece en la cartelera." : "Evento inactivado: ya no aparece en la cartelera.",
                Dato = _mapper.Map<EventoDto>(evento)
            };
        }

        public async Task<Respuesta<EventoDto>> EliminarAsync(int id, CancellationToken cancellationToken = default)
        {
            if (await _eventoRepository.TieneVentasAsync(id, cancellationToken))
            {
                return RespuestaFactory.Error<EventoDto>("El evento tiene entradas vendidas y no se puede eliminar. Puede inactivarlo.", 409);
            }

            if (!await _eventoRepository.DeleteAsync(id, cancellationToken))
            {
                return RespuestaFactory.Error<EventoDto>("El evento no existe.", 404);
            }

            return new Respuesta<EventoDto> { Mensaje = "Evento eliminado correctamente." };
        }

        public async Task<ImagenDto?> ObtenerImagenAsync(int idImagen, CancellationToken cancellationToken = default)
        {
            var imagen = await _eventoRepository.ObtenerImagenAsync(idImagen, cancellationToken);
            return imagen is null ? null : _mapper.Map<ImagenDto>(imagen);
        }

        private static string? ValidarReglas(Evento evento)
        {
            if (!evento.ValidarReglaNegocioCategoria())
            {
                return "La categoría no es válida.";
            }

            if (!evento.ValidarReglaNegocioDistribucion())
            {
                return $"La distribución debe tener entre 1 y {Evento.MaximoFilas} filas y entre 1 y {Evento.MaximoAsientosPorFila} asientos por fila.";
            }

            if (!evento.ValidarReglaNegocioPrecio())
            {
                return "El precio no puede ser negativo.";
            }

            return null;
        }

        /// <summary>
        /// Valida cantidad, tipo y tamanno de las imagenes.
        /// </summary>
        /// <param name="imagenes">Imagenes recibidas.</param>
        /// <param name="obligatorias">Al crear son obligatorias; al editar son opcionales (vacio = conservar las actuales).</param>
        /// <returns>Mensaje de error o null si son validas.</returns>
        public static string? ValidarImagenes(List<ImagenSubidaDto> imagenes, bool obligatorias)
        {
            if (!obligatorias && imagenes.Count == 0)
            {
                return null;
            }

            if (imagenes.Count < ImagenEvento.MinimoPorEvento || imagenes.Count > ImagenEvento.MaximoPorEvento)
            {
                return $"Debe subir entre {ImagenEvento.MinimoPorEvento} y {ImagenEvento.MaximoPorEvento} imágenes del evento.";
            }

            var invalida = imagenes.FirstOrDefault(i => !ImagenEvento.EsTipoPermitido(i.TipoContenido));
            if (invalida is not null)
            {
                return $"El archivo {invalida.NombreArchivo} no es una imagen permitida (JPG, PNG, WEBP, GIF o SVG).";
            }

            var pesada = imagenes.FirstOrDefault(i => !ImagenEvento.EsTamannoValido(i.Contenido.LongLength));
            if (pesada is not null)
            {
                return $"La imagen {pesada.NombreArchivo} supera el tamaño máximo de 2 MB.";
            }

            return null;
        }

        private static List<ImagenEvento> CrearImagenes(List<ImagenSubidaDto> imagenes)
        {
            return imagenes.Select((imagen, indice) => new ImagenEvento
            {
                Contenido = imagen.Contenido,
                TipoContenido = imagen.TipoContenido,
                NombreArchivo = Path.GetFileName(imagen.NombreArchivo),
                Orden = indice + 1
            }).ToList();
        }

        private async Task<List<EventoDto>> MapearConImagenesAsync(List<Evento> eventos, CancellationToken cancellationToken)
        {
            var imagenes = await _eventoRepository.ObtenerIdsImagenesAsync(eventos.Select(e => e.Id), cancellationToken);

            return eventos.Select(evento =>
            {
                var dto = _mapper.Map<EventoDto>(evento);
                dto.YaOcurrio = evento.YaOcurrio(_reloj.Ahora);
                dto.ImagenesIds = imagenes.GetValueOrDefault(evento.Id) ?? new List<int>();
                return dto;
            }).ToList();
        }
    }
}
