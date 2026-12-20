using CinemaApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class GenreController : Controller
{
    private readonly ApplicationDbContext _db;
    public GenreController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync());

    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        ModelState.Remove(nameof(Genre.Movies));
        if (!ModelState.IsValid) return View(genre);

        _db.Genres.Add(genre);          // EF génère le Guid automatiquement
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}