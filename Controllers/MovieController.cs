using CinemaApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RentalDbContext _rental;
    private readonly RentalService _rentalService;
    private readonly ReviewService _reviews;

    public MovieController(ApplicationDbContext db, RentalDbContext rental,
                           RentalService rentalService, ReviewService reviews)
    {
        _db = db;
        _rental = rental;
        _rentalService = rentalService;
        _reviews = reviews;
    }

    public async Task<IActionResult> Index()
    {
        var movies = await _db.Movies.AsNoTracking()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ToListAsync();
        return View(movies);
    }

    // SQL Server (film) + MongoDB (avis, moyenne)
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _db.Movies.AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();

        var vm = new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = await _reviews.GetByMovieAsync(id),
            AverageRating = await _reviews.GetAverageAsync(id),
            Customers = await _rental.Customers.AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
                .ToListAsync()
        };
        return View(vm);
    }

    public IActionResult Create()
    {
        LoadGenres();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        ModelState.Remove(nameof(Movie.Genre));
        if (!ModelState.IsValid)
        {
            LoadGenres(movie.GenreId);
            return View(movie);
        }

        movie.IsAvailable = true;
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();
        LoadGenres(movie.GenreId);
        return View(movie);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Name,GenreId,IsAvailable,RowVersion")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        ModelState.Remove(nameof(Movie.Genre));
        if (!ModelState.IsValid)
        {
            LoadGenres(movie.GenreId);
            return View(movie);
        }

        try
        {
            _db.Update(movie);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError("", "Ce film a été modifié par quelqu'un d'autre. Rechargez la page.");
            LoadGenres(movie.GenreId);
            return View(movie);
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _db.Movies.AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie != null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // Location : appelle le service (2 bases)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var (ok, error) = await _rentalService.RentAsync(id, customerId);
        if (ok) TempData["Success"] = "Location enregistrée.";
        else TempData["Error"] = error;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Avis : MongoDB
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, int rating, string? comment, string? tags)
    {
        if (rating < 1 || rating > 5)
        {
            TempData["Error"] = "La note doit être comprise entre 1 et 5.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await _reviews.AddAsync(new Review
        {
            MovieId = id,
            Rating = rating,
            Comment = comment,
            Tags = (tags ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList()
        });
        return RedirectToAction(nameof(Details), new { id });
    }

    private void LoadGenres(Guid? selected = null)
    {
        ViewBag.Genres = _db.Genres.AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new SelectListItem
            {
                Text = g.Name,
                Value = g.Id.ToString(),
                Selected = selected != null && g.Id == selected
            })
            .ToList();
    }
}