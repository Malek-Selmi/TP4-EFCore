using CinemaApp.Models;
using MongoDB.Driver;

public class ReviewService
{
    private readonly IMongoCollection<Review> _col;

    public ReviewService(IConfiguration cfg)
    {
        var client = new MongoClient(cfg["MongoSettings:ConnectionString"]);
        _col = client.GetDatabase(cfg["MongoSettings:Database"])
                     .GetCollection<Review>("reviews");
    }

    // 1) Tous les avis d'un film
    public async Task<List<Review>> GetByMovieAsync(int movieId) =>
        await _col.Find(r => r.MovieId == movieId)
                  .SortByDescending(r => r.CreatedAt)
                  .ToListAsync();

    // 2) Insérer un avis
    public Task AddAsync(Review review) => _col.InsertOneAsync(review);

    // 3) Moyenne des notes
    public async Task<double> GetAverageAsync(int movieId)
    {
        var result = await _col.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Avg = g.Average(x => x.Rating) })
            .FirstOrDefaultAsync();
        return result?.Avg ?? 0;
    }
}