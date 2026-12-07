using AutoMapper;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.Application.Services
{
    public class OrdenServicio : IOrdenServicio
    {
        private readonly IOrdenRepository _ordenRepository;
        private readonly IMapper _mapper;

        public OrdenServicio(IOrdenRepository ordenRepository, IMapper mapper)
        {
            _ordenRepository = ordenRepository;
            _mapper = mapper;
        }

        public async Task<List<OrdenDto>> ObtenerHistorialAsync(int idUsuario, CancellationToken cancellationToken = default)
        {
            var ordenes = await _ordenRepository.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
            return _mapper.Map<List<OrdenDto>>(ordenes);
        }
    }
}
