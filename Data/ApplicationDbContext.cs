using CinemaApp.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();
    // Pas de DbSet<Customer> ici : Customer appartient à RentalDbContext

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        mb.Entity<Movie>()
          .HasOne(m => m.Genre)
          .WithMany(g => g.Movies)
          .HasForeignKey(m => m.GenreId)
          .OnDelete(DeleteBehavior.Restrict);

        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        var genres = JsonSerializer.Deserialize<List<Genre>>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? new List<Genre>();
        mb.Entity<Genre>().HasData(genres);

        var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
        var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

        mb.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception",    GenreId = scienceFiction, IsAvailable = true },
            new Movie { Id = 2, Name = "Gladiator",    GenreId = action,         IsAvailable = true },
            new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true });

}
}

public class RentalDbContext : DbContext
{
    public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.HasDefaultSchema("rental");

        mb.Entity<Customer>()
          .HasOne(c => c.MembershipType)
          .WithMany()
          .HasForeignKey(c => c.MembershipTypeId)
          .OnDelete(DeleteBehavior.Restrict);

        mb.Entity<Rental>()
          .HasOne(r => r.Customer)
          .WithMany(c => c.Rentals)
          .HasForeignKey(r => r.CustomerId)
          .OnDelete(DeleteBehavior.Restrict);

        mb.Entity<MembershipType>().HasData(
            new MembershipType { Id = 1, Name = "Standard", DiscountPercent = 0 },
            new MembershipType { Id = 2, Name = "Premium",  DiscountPercent = 10 },
            new MembershipType { Id = 3, Name = "Gold",     DiscountPercent = 20 });

        mb.Entity<Customer>().HasData(
            new Customer { Id = 1, Name = "Amal Ben Salah",   Email = "amal@example.com",    MembershipTypeId = 2 },
            new Customer { Id = 2, Name = "Youssef Trabelsi", Email = "youssef@example.com", MembershipTypeId = 1 });
            }
}