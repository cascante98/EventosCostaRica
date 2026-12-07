using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EventosCostaRica.Domain;
using EventosCostaRica.Infrastructure.Data;

namespace EventosCostaRica.Application.Configuracion
{
    // Aplica las migraciones pendientes (Code First) y carga los datos semilla la primera vez
    public static class InicializadorBaseDatos
    {
        private record UsuarioSemilla(string Usuario, string Nombre, string Correo, string Contrasenna, string Rol, bool Activo = true);

        private static readonly UsuarioSemilla[] Usuarios =
        [
            new("admin", "Administrador del Sistema", "admin@eventoscr.com", "Admin123", Rol.Administrador),
            new("asociado", "Andrea Mora Solís", "asociado@eventoscr.com", "Asociado123", Rol.Asociado),
            new("maria", "María Jiménez Rojas", "maria@eventoscr.com", "Maria123", Rol.Asociado),
            new("carlos", "Carlos Vargas Castro", "carlos@eventoscr.com", "Carlos123", Rol.Asociado),
            new("pedro", "Pedro Quesada Brenes", "pedro@eventoscr.com", "Pedro123", Rol.Asociado, Activo: false)
        ];

        /// <summary>
        /// Crea o actualiza la base de datos con las migraciones y carga los datos de prueba si esta vacia.
        /// </summary>
        public static async Task InicializarBaseDatosAsync(this IServiceProvider proveedor)
        {
            using var scope = proveedor.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            if (!context.Database.GetMigrations().Any())
            {
                throw new InvalidOperationException(
                    "No hay migraciones. En la Consola del Administrador de paquetes ejecute: " +
                    "Add-Migration Inicial -Project EventosCostaRica.Infrastructure -StartupProject EventosCostaRica");
            }

            await context.Database.MigrateAsync();

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();

            await CrearRolesAsync(roleManager);
            await CrearUsuariosAsync(userManager);

            if (!await context.Eventos.AnyAsync())
            {
                await CrearEventosYComprasAsync(context, userManager);
            }
        }

        private static async Task CrearRolesAsync(RoleManager<IdentityRole<int>> roleManager)
        {
            foreach (var rol in Rol.Todos)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole<int>(rol));
                }
            }
        }

        private static async Task CrearUsuariosAsync(UserManager<Usuario> userManager)
        {
            foreach (var semilla in Usuarios)
            {
                if (await userManager.FindByNameAsync(semilla.Usuario) is not null)
                {
                    continue;
                }

                var usuario = new Usuario
                {
                    UserName = semilla.Usuario,
                    Email = semilla.Correo,
                    EmailConfirmed = true,
                    NombreCompleto = semilla.Nombre,
                    Activo = semilla.Activo,
                    FechaCreacion = DateTime.Now
                };

                var resultado = await userManager.CreateAsync(usuario, semilla.Contrasenna);
                if (!resultado.Succeeded)
                {
                    throw new InvalidOperationException($"No se pudo crear el usuario semilla {semilla.Usuario}: " +
                        string.Join(" ", resultado.Errors.Select(e => e.Description)));
                }

                await userManager.AddToRoleAsync(usuario, semilla.Rol);
            }
        }

        private static async Task CrearEventosYComprasAsync(ApplicationDbContext context, UserManager<Usuario> userManager)
        {
            var hoy = DateTime.Today;
            var ahora = DateTime.Now;

            var jazz = NuevoEvento(1, "Festival de Jazz Nacional", "Concierto", "Teatro Nacional, San José",
                "Una noche con las mejores agrupaciones de jazz del país, con invitados internacionales.",
                hoy.AddDays(15).AddHours(19), 15000, 10, 10, "#1d4ed8", "#06b6d4", "🎷");
            var taller = NuevoEvento(2, "Taller de Fotografía Urbana", "Taller", "Centro Cultural, Barrio Amón",
                "Taller práctico de 4 horas: composición, luz natural y edición básica. Cupo limitado.",
                hoy.AddDays(8).AddHours(9), 12000, 4, 8, "#7c3aed", "#ec4899", "📷");
            var charla = NuevoEvento(3, "Charla: Inteligencia Artificial para Todos", "Charla", "Auditorio Universitario, San Pedro",
                "Qué es la IA, cómo se usa en el día a día y qué oportunidades abre en Costa Rica.",
                hoy.AddDays(22).AddHours(18), 5000, 8, 10, "#0f766e", "#22c55e", "🤖");
            var comedia = NuevoEvento(4, "Noche de Comedia", "Comedia", "Centro de Convenciones, Heredia",
                "Stand-up con comediantes costarricenses. Mayores de 15 años.",
                hoy.AddDays(30).AddHours(21), 8000, 10, 12, "#ea580c", "#facc15", "🎤");
            var teatro = NuevoEvento(5, "La Casa de Bernarda Alba", "Teatro", "Teatro Melico Salazar, San José",
                "Clásico de García Lorca interpretado por la Compañía Nacional de Teatro.",
                hoy.AddDays(45).AddHours(20), 10000, 10, 10, "#9f1239", "#f97316", "🎭");
            teatro.Activo = false; // Evento inactivo: no aparece en la cartelera

            var sinfonico = NuevoEvento(6, "Concierto Sinfónico de Verano", "Concierto", "Teatro Nacional, San José",
                "La Orquesta Sinfónica interpreta clásicos del cine. (Evento ya realizado, con reseñas.)",
                hoy.AddDays(-10).AddHours(20), 12000, 10, 10, "#1e3a8a", "#a855f7", "🎻");

            var eventos = new[] { jazz, taller, charla, comedia, teatro, sinfonico };
            context.Eventos.AddRange(eventos);
            await context.SaveChangesAsync();

            var asociado = (await userManager.FindByNameAsync("asociado"))!;
            var maria = (await userManager.FindByNameAsync("maria"))!;
            var carlos = (await userManager.FindByNameAsync("carlos"))!;

            // Compras del evento ya realizado (permiten escribir resennas)
            AgregarOrden(context, asociado, sinfonico, ["A1", "A2"], hoy.AddDays(-20));
            AgregarOrden(context, maria, sinfonico, ["B1"], hoy.AddDays(-18));
            AgregarOrden(context, carlos, sinfonico, ["C1"], hoy.AddDays(-15));

            // Compras de la ultima semana (alimentan los graficos del dashboard).
            // El taller queda con 6 de 32 cupos: aparece como "proximo a agotarse"
            AgregarOrden(context, maria, taller, ["A1", "A2", "A3", "A4", "A5", "A6"], hoy.AddDays(-6).AddHours(10));
            AgregarOrden(context, carlos, taller, ["B1", "B2", "B3", "B4"], hoy.AddDays(-5).AddHours(15));
            AgregarOrden(context, maria, taller, ["A7", "A8", "B5", "B6", "B7", "B8"], hoy.AddDays(-3).AddHours(11));
            AgregarOrden(context, asociado, jazz, ["C5", "C6"], hoy.AddDays(-2).AddHours(20));
            AgregarOrden(context, carlos, taller, ["C1", "C2", "C3", "C4", "C5", "C6"], hoy.AddDays(-1).AddHours(9));
            AgregarOrden(context, maria, jazz, ["D1", "D2", "D3", "D4"], hoy.AddDays(-1).AddHours(18));
            AgregarOrden(context, carlos, taller, ["C7", "C8", "D1", "D2"], ahora.AddMinutes(-30));
            AgregarOrden(context, maria, comedia, ["E5", "E6", "E7"], ahora.AddMinutes(-10));

            // Resennas: una aprobada (visible) y una pendiente de moderar
            context.Resenas.AddRange(
                new Resena
                {
                    FkEvento = sinfonico.Id, FkUsuario = maria.Id, Calificacion = 5, Estado = EstadoResena.Aprobada,
                    Comentario = "¡Espectacular! La orquesta sonó increíble y el repertorio de películas fue un acierto.",
                    Fecha = hoy.AddDays(-9), FechaModeracion = hoy.AddDays(-8)
                },
                new Resena
                {
                    FkEvento = sinfonico.Id, FkUsuario = carlos.Id, Calificacion = 4, Estado = EstadoResena.Pendiente,
                    Comentario = "Muy buen concierto, aunque el ingreso al teatro estuvo un poco lento.",
                    Fecha = hoy.AddDays(-8)
                });

            await context.SaveChangesAsync();

            // Los cupos disponibles quedan coherentes con las entradas vendidas
            foreach (var evento in eventos)
            {
                var vendidas = await context.Tickets.CountAsync(t => t.FkEvento == evento.Id);
                evento.RecalcularDisponibles(vendidas);
            }

            await context.SaveChangesAsync();
        }

        private static Evento NuevoEvento(int consecutivo, string nombre, string categoria, string lugar, string descripcion,
            DateTime fecha, decimal precio, int filas, int asientosPorFila, string color1, string color2, string emoji)
        {
            var evento = new Evento
            {
                Codigo = Evento.CrearCodigo(consecutivo),
                Nombre = nombre,
                Categoria = categoria,
                Lugar = lugar,
                Descripcion = descripcion,
                FechaEvento = fecha,
                Precio = precio,
                Filas = filas,
                AsientosPorFila = asientosPorFila,
                Activo = true
            };
            evento.EntradasDisponibles = evento.Aforo();

            // 3 imagenes por evento, guardadas como archivos SVG dentro de la base de datos
            string[] titulos = ["Portada", "El escenario", "El público"];
            for (var i = 0; i < titulos.Length; i++)
            {
                evento.Imagenes.Add(new ImagenEvento
                {
                    Orden = i + 1,
                    NombreArchivo = $"{evento.Codigo.ToLowerInvariant()}-{i + 1}.svg",
                    TipoContenido = "image/svg+xml",
                    Contenido = Encoding.UTF8.GetBytes(CrearSvg(nombre, titulos[i], color1, color2, emoji, i))
                });
            }

            return evento;
        }

        private static void AgregarOrden(ApplicationDbContext context, Usuario usuario, Evento evento, string[] asientos, DateTime fecha)
        {
            var detalle = new DetalleOrden { FkEvento = evento.Id, PrecioUnitario = evento.Precio };
            foreach (var asiento in asientos)
            {
                Ticket.TryParseCodigoAsiento(asiento, out var fila, out var numero);
                detalle.Tickets.Add(new Ticket { Codigo = Guid.NewGuid(), FkEvento = evento.Id, Fila = fila, Numero = numero });
            }
            detalle.CalcularSubtotal();

            var orden = new Orden { FkUsuario = usuario.Id, FechaOrden = fecha };
            orden.Detalles.Add(detalle);
            orden.CalcularTotal();
            context.Ordenes.Add(orden);
        }

        // Ilustracion simple en SVG (degradado + figuras + texto) para los eventos de prueba
        private static string CrearSvg(string nombre, string subtitulo, string color1, string color2, string emoji, int variante)
        {
            var titulo = System.Security.SecurityElement.Escape(nombre);
            var figuras = variante switch
            {
                0 => "<circle cx='1020' cy='120' r='220' fill='white' fill-opacity='.12'/><circle cx='160' cy='560' r='180' fill='white' fill-opacity='.10'/>",
                1 => "<rect x='0' y='430' width='1200' height='170' fill='black' fill-opacity='.25'/><polygon points='300,0 420,0 600,430 120,430' fill='white' fill-opacity='.10'/><polygon points='780,0 900,0 1080,430 600,430' fill='white' fill-opacity='.10'/>",
                _ => string.Concat(Enumerable.Range(0, 12).Select(i => $"<circle cx='{60 + i * 100}' cy='{520 + (i % 2) * 30}' r='45' fill='black' fill-opacity='.25'/>"))
            };

            return $"""
                <svg xmlns='http://www.w3.org/2000/svg' width='1200' height='600' viewBox='0 0 1200 600'>
                  <defs><linearGradient id='g' x1='0' y1='0' x2='1' y2='1'><stop offset='0' stop-color='{color1}'/><stop offset='1' stop-color='{color2}'/></linearGradient></defs>
                  <rect width='1200' height='600' fill='url(#g)'/>
                  {figuras}
                  <text x='600' y='250' font-size='140' text-anchor='middle'>{emoji}</text>
                  <text x='600' y='360' font-family='Segoe UI, Arial, sans-serif' font-size='54' font-weight='700' fill='white' text-anchor='middle'>{titulo}</text>
                  <text x='600' y='415' font-family='Segoe UI, Arial, sans-serif' font-size='30' fill='white' fill-opacity='.85' text-anchor='middle'>{subtitulo}</text>
                </svg>
                """;
        }
    }
}
