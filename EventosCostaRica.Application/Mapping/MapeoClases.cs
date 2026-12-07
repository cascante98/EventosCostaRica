using AutoMapper;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Domain;

namespace EventosCostaRica.Application.Mapping
{
    public class MapeoClases : Profile
    {
        public MapeoClases()
        {
            // ----- Usuario (Identity) -----
            CreateMap<Usuario, UsuarioDto>()
                .ForMember(d => d.NombreUsuario, o => o.MapFrom(s => s.UserName))
                .ForMember(d => d.Correo, o => o.MapFrom(s => s.Email))
                .ForMember(d => d.Rol, o => o.Ignore()) // El rol se lee de Identity en el servicio
                .ForMember(d => d.Contrasenna, o => o.Ignore()); // La contrasenna nunca sale hacia la vista

            // ----- Evento -----
            CreateMap<Evento, EventoDto>()
                .ForMember(d => d.Aforo, o => o.MapFrom(s => s.Aforo()))
                .ForMember(d => d.EntradasVendidas, o => o.MapFrom(s => s.EntradasVendidas()))
                .ForMember(d => d.EstaAgotado, o => o.MapFrom(s => s.EstaAgotado()))
                .ForMember(d => d.BajoAforo, o => o.MapFrom(s => s.TieneBajoAforo()))
                .ForMember(d => d.YaOcurrio, o => o.MapFrom(s => s.FechaEvento <= DateTime.Now))
                .ForMember(d => d.ImagenesIds, o => o.MapFrom(s => s.Imagenes.OrderBy(i => i.Orden).Select(i => i.Id)));

            CreateMap<EventoDto, Evento>()
                .ForMember(d => d.Codigo, o => o.Ignore())
                .ForMember(d => d.EntradasDisponibles, o => o.Ignore())
                .ForMember(d => d.FechaCreacion, o => o.Ignore())
                .ForMember(d => d.Imagenes, o => o.Ignore())
                .ForMember(d => d.Tickets, o => o.Ignore())
                .ForMember(d => d.Resenas, o => o.Ignore());

            CreateMap<ImagenEvento, ImagenDto>();

            // ----- Ordenes -----
            CreateMap<Ticket, TicketDto>()
                .ForMember(d => d.Asiento, o => o.MapFrom(s => s.CodigoAsiento()));

            CreateMap<DetalleOrden, DetalleOrdenDto>()
                .ForMember(d => d.IdEvento, o => o.MapFrom(s => s.FkEvento))
                .ForMember(d => d.NombreEvento, o => o.MapFrom(s => s.FkEventoNavigation.Nombre))
                .ForMember(d => d.Lugar, o => o.MapFrom(s => s.FkEventoNavigation.Lugar))
                .ForMember(d => d.FechaEvento, o => o.MapFrom(s => s.FkEventoNavigation.FechaEvento))
                .ForMember(d => d.Tickets, o => o.MapFrom(s => s.Tickets.OrderBy(t => t.Fila).ThenBy(t => t.Numero)));

            CreateMap<Orden, OrdenDto>();

            // ----- Resennas -----
            CreateMap<Resena, ResenaDto>()
                .ForMember(d => d.IdEvento, o => o.MapFrom(s => s.FkEvento))
                .ForMember(d => d.NombreEvento, o => o.MapFrom(s => s.FkEventoNavigation.Nombre))
                .ForMember(d => d.NombreUsuario, o => o.MapFrom(s => s.FkUsuarioNavigation.NombreCompleto));
        }
    }
}
