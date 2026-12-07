using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using EventosCostaRica.Application.Mapping;
using EventosCostaRica.Application.Seguridad;
using EventosCostaRica.Application.Services;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Data;
using EventosCostaRica.Infrastructure.Repository;

namespace EventosCostaRica.Application.Configuracion
{
    // Registro de dependencias compartido por la Web MVC y la API: ambas usan los mismos
    // repositorios, servicios e Identity (no se duplica logica de negocio)
    public static class InyeccionDependencias
    {
        public static IServiceCollection AgregarEventosCostaRica(this IServiceCollection services, IConfiguration configuracion)
        {
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(configuracion.GetConnectionString("DefaultConnection")));

            // ASP.NET Identity: usuarios, roles, hash de contrasennas y tokens (restablecer contrasenna)
            services.AddIdentityCore<Usuario>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.Password.RequiredLength = 6;
                    options.Password.RequireDigit = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                })
                .AddRoles<IdentityRole<int>>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddSignInManager()
                .AddDefaultTokenProviders()
                .AddErrorDescriber<ErroresIdentityEspannol>();

            // Repositorios
            services.AddScoped<IEventoRepository, EventoRepository>();
            services.AddScoped<ITicketRepository, TicketRepository>();
            services.AddScoped<ICarritoRepository, CarritoRepository>();
            services.AddScoped<IOrdenRepository, OrdenRepository>();
            services.AddScoped<IResenaRepository, ResenaRepository>();
            services.AddScoped<IUsuarioRepository, UsuarioRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();

            // Servicios
            services.AddSingleton<IReloj, RelojSistema>();
            services.AddScoped<IUsuarioServicio, UsuarioServicio>();
            services.AddScoped<IEventoServicio, EventoServicio>();
            services.AddScoped<ICarritoServicio, CarritoServicio>();
            services.AddScoped<IOrdenServicio, OrdenServicio>();
            services.AddScoped<IResenaServicio, ResenaServicio>();
            services.AddScoped<IDashboardServicio, DashboardServicio>();

            // JWT (la Web lo genera para el navegador y la API lo genera en /api/auth/login)
            services.Configure<ConfiguracionJwt>(configuracion.GetSection(ConfiguracionJwt.Seccion));
            services.AddSingleton<IGeneradorToken, GeneradorToken>();

            services.AddAutoMapper(cfg => { }, typeof(MapeoClases));

            return services;
        }
    }
}
