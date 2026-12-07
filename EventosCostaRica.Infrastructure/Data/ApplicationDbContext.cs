using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using EventosCostaRica.Domain;

namespace EventosCostaRica.Infrastructure.Data;

// Contexto de EF Core (Code First). Hereda de IdentityDbContext para que ASP.NET Identity cree sus tablas
// (AspNetUsers, AspNetRoles, AspNetUserRoles...) en la misma base de datos que el resto del sistema
public class ApplicationDbContext : IdentityDbContext<Usuario, IdentityRole<int>, int>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Evento> Eventos { get; set; }

    public virtual DbSet<ImagenEvento> ImagenesEvento { get; set; }

    public virtual DbSet<CarritoItem> CarritoItems { get; set; }

    public virtual DbSet<Orden> Ordenes { get; set; }

    public virtual DbSet<DetalleOrden> DetallesOrden { get; set; }

    public virtual DbSet<Ticket> Tickets { get; set; }

    public virtual DbSet<Resena> Resenas { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Primero la configuracion de las tablas de Identity
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.Property(e => e.NombreCompleto).HasMaxLength(150).IsRequired();
            entity.Property(e => e.FechaCreacion).HasDefaultValueSql("GETDATE()");
        });

        modelBuilder.Entity<Evento>(entity =>
        {
            entity.ToTable("Eventos", t =>
            {
                // Ultima defensa contra la sobreventa: la BD nunca acepta cupos negativos
                t.HasCheckConstraint("CK_Eventos_EntradasDisponibles", "[EntradasDisponibles] >= 0");
                t.HasCheckConstraint("CK_Eventos_Precio", "[Precio] >= 0");
            });

            entity.HasIndex(e => e.Codigo, "IX_Eventos_Codigo").IsUnique();
            entity.HasIndex(e => new { e.Activo, e.FechaEvento }, "IX_Eventos_Activo_Fecha");

            entity.Property(e => e.Codigo).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Nombre).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Descripcion).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.Categoria).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Lugar).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Precio).HasColumnType("decimal(10,2)");
            entity.Property(e => e.FechaCreacion).HasDefaultValueSql("GETDATE()");
        });

        modelBuilder.Entity<ImagenEvento>(entity =>
        {
            entity.ToTable("ImagenesEvento");

            entity.Property(e => e.Contenido).HasColumnType("varbinary(max)").IsRequired();
            entity.Property(e => e.TipoContenido).HasMaxLength(50).IsRequired();
            entity.Property(e => e.NombreArchivo).HasMaxLength(200).IsRequired();
            entity.Property(e => e.FkEvento).HasColumnName("FKEvento");

            entity.HasOne(d => d.FkEventoNavigation).WithMany(p => p.Imagenes)
                .HasForeignKey(d => d.FkEvento).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CarritoItem>(entity =>
        {
            entity.ToTable("CarritoItems");

            // El mismo asiento no se agrega dos veces al carrito del mismo usuario
            entity.HasIndex(e => new { e.FkUsuario, e.FkEvento, e.Fila, e.Numero }, "IX_CarritoItems_Usuario_Asiento").IsUnique();

            entity.Property(e => e.FkUsuario).HasColumnName("FKUsuario");
            entity.Property(e => e.FkEvento).HasColumnName("FKEvento");
            entity.Property(e => e.FechaAgregado).HasDefaultValueSql("GETDATE()");

            entity.HasOne(d => d.FkUsuarioNavigation).WithMany(p => p.ItemsCarrito)
                .HasForeignKey(d => d.FkUsuario).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(d => d.FkEventoNavigation).WithMany()
                .HasForeignKey(d => d.FkEvento).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Orden>(entity =>
        {
            entity.ToTable("Ordenes");

            entity.Property(e => e.FkUsuario).HasColumnName("FKUsuario");
            entity.Property(e => e.Total).HasColumnType("decimal(12,2)");
            entity.Property(e => e.FechaOrden).HasDefaultValueSql("GETDATE()");
            entity.HasIndex(e => e.FechaOrden, "IX_Ordenes_Fecha");

            // Restrict: un usuario con compras no se borra (se inactiva)
            entity.HasOne(d => d.FkUsuarioNavigation).WithMany(p => p.Ordenes)
                .HasForeignKey(d => d.FkUsuario).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DetalleOrden>(entity =>
        {
            entity.ToTable("DetallesOrden");

            entity.Property(e => e.FkOrden).HasColumnName("FKOrden");
            entity.Property(e => e.FkEvento).HasColumnName("FKEvento");
            entity.Property(e => e.PrecioUnitario).HasColumnType("decimal(10,2)");
            entity.Property(e => e.Subtotal).HasColumnType("decimal(12,2)");

            entity.HasOne(d => d.FkOrdenNavigation).WithMany(p => p.Detalles)
                .HasForeignKey(d => d.FkOrden).OnDelete(DeleteBehavior.Cascade);
            // Restrict: un evento con ventas no se borra (se inactiva)
            entity.HasOne(d => d.FkEventoNavigation).WithMany()
                .HasForeignKey(d => d.FkEvento).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("Tickets");

            // Un asiento solo se vende una vez por evento (protege contra compras simultaneas)
            entity.HasIndex(e => new { e.FkEvento, e.Fila, e.Numero }, "IX_Tickets_Evento_Asiento").IsUnique();
            entity.HasIndex(e => e.Codigo, "IX_Tickets_Codigo").IsUnique();

            entity.Property(e => e.FkDetalleOrden).HasColumnName("FKDetalleOrden");
            entity.Property(e => e.FkEvento).HasColumnName("FKEvento");

            entity.HasOne(d => d.FkDetalleOrdenNavigation).WithMany(p => p.Tickets)
                .HasForeignKey(d => d.FkDetalleOrden).OnDelete(DeleteBehavior.Cascade);
            // Restrict para evitar multiples rutas de borrado en cascada (Evento -> Ticket y Evento -> DetalleOrden -> Ticket)
            entity.HasOne(d => d.FkEventoNavigation).WithMany(p => p.Tickets)
                .HasForeignKey(d => d.FkEvento).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Resena>(entity =>
        {
            entity.ToTable("Resenas", t => t.HasCheckConstraint("CK_Resenas_Calificacion", "[Calificacion] BETWEEN 1 AND 5"));

            // Un asociado escribe una sola resenna por evento
            entity.HasIndex(e => new { e.FkUsuario, e.FkEvento }, "IX_Resenas_Usuario_Evento").IsUnique();
            entity.HasIndex(e => e.Estado, "IX_Resenas_Estado");

            entity.Property(e => e.FkEvento).HasColumnName("FKEvento");
            entity.Property(e => e.FkUsuario).HasColumnName("FKUsuario");
            entity.Property(e => e.Comentario).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.Estado).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Fecha).HasDefaultValueSql("GETDATE()");

            entity.HasOne(d => d.FkEventoNavigation).WithMany(p => p.Resenas)
                .HasForeignKey(d => d.FkEvento).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(d => d.FkUsuarioNavigation).WithMany(p => p.Resenas)
                .HasForeignKey(d => d.FkUsuario).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
