using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _context.Categories
            .Include(c => c.Equipments)
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(categories);
    }

    public IActionResult Create()
    {
        return View(new Category());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Category category)
    {
        await ValidateAsync(category);

        if (!ModelState.IsValid)
            return View(category);

        _context.Add(category);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Category \"{category.Name}\" created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var category = await FindAsync(id);
        return category is null ? NotFound() : View(category);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        return category is null ? NotFound() : View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, [Bind("Id,Name")] Category input)
    {
        if (id != input.Id)
            return NotFound();

        var category = await _context.Categories.FindAsync(id);
        if (category is null)
            return NotFound();

        await ValidateAsync(input);

        if (!ModelState.IsValid)
            return View(input);

        category.Name = input.Name;
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Category \"{category.Name}\" updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var category = await FindAsync(id);
        return category is null ? NotFound() : View(category);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await FindAsync(id);
        if (category is null)
            return NotFound();

        if (category.Equipments.Count > 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "This category still has equipment and cannot be deleted.");

            return View("Delete", category);
        }

        _context.Remove(category);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Category \"{category.Name}\" deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateAsync(Category category)
    {
        category.Name = category.Name?.Trim() ?? string.Empty;

        if (await _context.Categories.AnyAsync(c =>
            c.Id != category.Id && c.Name == category.Name))
        {
            ModelState.AddModelError(
                nameof(Category.Name),
                "A category with this name already exists.");
        }
    }

    private Task<Category?> FindAsync(int id)
    {
        return _context.Categories
            .Include(c => c.Equipments)
            .FirstOrDefaultAsync(c => c.Id == id);
    }
}