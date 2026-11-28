using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using portfoliositeapi.Models;
// Alias: binnen IdentityDbContext betekent "Roles" de tabel met rollen,
// dus de rolnamen-klasse krijgt hier een andere naam.
using RolNamen = portfoliositeapi.Auth.Roles;

namespace Portfoliositeapi.Data;

// IdentityDbContext voegt de tabellen AspNetUsers, AspNetRoles, AspNetUserRoles, enz. toe.
public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Project> Projects { get; set; }
    public DbSet<Blogpost> Blogposts { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Eerst Identity zijn tabellen laten configureren.
        base.OnModelCreating(builder);

        // De drie rollen worden via de migratie in de database gezet.
        // Vaste Id's en ConcurrencyStamps, zodat EF niet bij elke migratie denkt dat er iets veranderd is.
        builder.Entity<IdentityRole>().HasData(
            new IdentityRole
            {
                Id = "6f1c2a3e-0001-4000-8000-000000000001",
                Name = RolNamen.Gast,
                NormalizedName = RolNamen.Gast.ToUpperInvariant(),
                ConcurrencyStamp = "6f1c2a3e-1001-4000-8000-000000000001"
            },
            new IdentityRole
            {
                Id = "6f1c2a3e-0002-4000-8000-000000000002",
                Name = RolNamen.Editor,
                NormalizedName = RolNamen.Editor.ToUpperInvariant(),
                ConcurrencyStamp = "6f1c2a3e-1002-4000-8000-000000000002"
            },
            new IdentityRole
            {
                Id = "6f1c2a3e-0003-4000-8000-000000000003",
                Name = RolNamen.Admin,
                NormalizedName = RolNamen.Admin.ToUpperInvariant(),
                ConcurrencyStamp = "6f1c2a3e-1003-4000-8000-000000000003"
            });
    }
}