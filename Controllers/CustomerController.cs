using CinemaApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;
    public CustomerController(RentalDbContext db) => _db = db;

    // Méthode A : Include
    public async Task<IActionResult> Index()
    {
        var query = _db.Customers
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        Console.WriteLine("=== SQL Include ===\n" + query.ToQueryString());
        return View(await query.ToListAsync());
    }

    // Méthode B : projection (URL /Customer/IndexVm)
    public async Task<IActionResult> IndexVm()
    {
        var query = _db.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListVM
            {
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType.DiscountPercent
            });

        Console.WriteLine("=== SQL Select ===\n" + query.ToQueryString());
        return View(await query.ToListAsync());
    }

    public IActionResult Create() { LoadMemberships(); return View(); }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(Customer c)
    {
        ModelState.Remove(nameof(Customer.MembershipType));
        ModelState.Remove(nameof(Customer.Rentals));
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            LoadMemberships();
            return View(c);
        }
        _db.Customers.Add(c);
        _db.SaveChanges();
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships() =>
        ViewBag.Memberships = _db.MembershipTypes.AsNoTracking()
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
}