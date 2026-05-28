using Microsoft.EntityFrameworkCore;
using OgnibApi.Models;
using OgnibApi.Helpers;
using System;
using System.Linq;

namespace OgnibApi.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; } = null!;
        public DbSet<Rol> Roles { get; set; } = null!;
        public DbSet<Permiso> Permisos { get; set; } = null!;
        public DbSet<Partida> Partidas { get; set; } = null!;
        public DbSet<TipoPartida> TiposPartidas { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Restricción de unicidad para Usuario
            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.NombreUsuario)
                .IsUnique();

            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Correo)
                .IsUnique();

            // Relación Usuario - Rol (Muchos a Uno)
            modelBuilder.Entity<Usuario>()
                .HasOne(u => u.Rol)
                .WithMany(r => r.Usuarios)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relación Partida - Creador (Muchos a Uno)
            modelBuilder.Entity<Partida>()
                .HasOne(p => p.Creador)
                .WithMany(u => u.PartidasCreadas)
                .HasForeignKey(p => p.CreadorId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relación Partida - TipoPartida (Muchos a Uno)
            modelBuilder.Entity<Partida>()
                .HasOne(p => p.TipoPartida)
                .WithMany(t => t.Partidas)
                .HasForeignKey(p => p.TipoPartidaId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relación Roles - Permisos (Muchos a Muchos)
            modelBuilder.Entity<Rol>()
                .HasMany(r => r.Permisos)
                .WithMany(p => p.Roles);
        }

        public void SeedDatabase()
        {
            // Garantiza que la base de datos y su esquema existan
            Database.EnsureCreated();

            // Si los roles ya están creados, la base de datos ya está inicializada
            if (Roles.Any()) return;

            // 1. Crear Roles de Bingo
            var adminRole = new Rol { Nombre = "Administrador" };
            var userRole = new Rol { Nombre = "Usuario" };

            Roles.AddRange(adminRole, userRole);
            SaveChanges();

            // 2. Crear Permisos de Bingo
            var createRoom = new Permiso { Nombre = "Crear Sala" };
            var joinRoom = new Permiso { Nombre = "Unirse a Sala" };
            var manageUsers = new Permiso { Nombre = "Administrar Usuarios" };

            Permisos.AddRange(createRoom, joinRoom, manageUsers);
            SaveChanges();

            // 3. Asignar Permisos a Roles
            adminRole.Permisos.Add(createRoom);
            adminRole.Permisos.Add(joinRoom);
            adminRole.Permisos.Add(manageUsers);

            userRole.Permisos.Add(createRoom);
            userRole.Permisos.Add(joinRoom);

            SaveChanges();

            // 4. Crear Tipos de Sala/Partida (Pública o Privada)
            var publicType = new TipoPartida { Nombre = "Pública" };
            var privateType = new TipoPartida { Nombre = "Privada" };

            TiposPartidas.AddRange(publicType, privateType);
            SaveChanges();

            // 5. Crear el Usuario Administrador Inicial
            var adminUser = new Usuario
            {
                NombreUsuario = "admin",
                Contrasena = PasswordHelper.HashPassword("123adminog"),
                Correo = "adminognib@ognib.com",
                Saldo = 99999m,
                RoleId = adminRole.Id
            };

            Usuarios.Add(adminUser);
            SaveChanges();

            // 6. Crear un par de salas de Bingo por defecto (Seed Data)
            var room1 = new Partida
            {
                Nombre = "Sala de la Suerte (Bingo 75)",
                PrecioCarton = 5.00m,
                Premio = 75.00m,
                Estado = "Esperando Jugadores",
                FechaCreacion = DateTime.Now,
                CreadorId = adminUser.Id,
                TipoPartidaId = publicType.Id
            };

            var room2 = new Partida
            {
                Nombre = "Megapremio Fin de Semana",
                PrecioCarton = 5.00m,
                Premio = 500.00m,
                Estado = "Jugando",
                FechaCreacion = DateTime.Now.AddMinutes(-10),
                CreadorId = adminUser.Id,
                TipoPartidaId = publicType.Id
            };

            Partidas.AddRange(room1, room2);
            SaveChanges();
        }
    }
}
