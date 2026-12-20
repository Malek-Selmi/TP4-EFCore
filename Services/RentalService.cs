using CinemaApp.Models;
using Microsoft.EntityFrameworkCore;

public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public async Task<(bool Success, string? Error)> RentAsync(int movieId, int customerId)
    {
        var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null) return (false, "Film introuvable.");
        if (!movie.IsAvailable) return (false, "Ce film n'est pas disponible.");

        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
            return (false, "Client introuvable.");

        // 1) Réserver le film (RowVersion protège contre la concurrence)
        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "Ce film vient d'être loué par quelqu'un d'autre.");
        }

        // 2) Créer la location ; en cas d'échec, compensation
        try
        {
            _rental.Rentals.Add(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rental.SaveChangesAsync();
            return (true, null);
        }
        catch
        {
            movie.IsAvailable = true;                 // compensation
            await _catalog.SaveChangesAsync();
            return (false, "Erreur lors de l'enregistrement de la location : opération annulée.");
        }
    }
}