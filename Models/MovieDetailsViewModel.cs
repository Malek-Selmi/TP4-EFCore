using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaApp.Models;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;
    public List<Review> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public List<SelectListItem> Customers { get; set; } = new();
}