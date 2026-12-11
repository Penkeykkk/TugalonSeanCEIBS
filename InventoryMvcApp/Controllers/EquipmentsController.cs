
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController : Controller
{
    private const string BoundFields =
        "Id,AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,AvailableStock,DateAcquired,IsOperational";

    private readonly ApplicationDbContext _context;

    public EquipmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private async Task<SelectList> CategoryListAsync(int? selected = null)
    {
        return new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(),
            nameof(Category.Id),
            nameof(Category.Name),
            selected);
    }

    private async Task ValidateAsync(Equipment equipment, int unitsOnLoan)
    {
        equipment.AssetTag = equipment.AssetTag?.Trim() ?? string.Empty;

        if (!await _context.Categories.AnyAsync(c => c.Id == equipment.CategoryId))
        {
            ModelState.AddModelError(nameof(Equipment.CategoryId),
                "Please select a category.");
        }

        var tag = equipment.AssetTag.ToUpper();

        if (await _context.Equipments.AnyAsync(e =>
            e.Id != equipment.Id && e.AssetTag.ToUpper() == tag))
        {
            ModelState.AddModelError(nameof(Equipment.AssetTag),
                "This asset tag is already in use.");
        }

        if (equipment.AvailableStock > equipment.TotalQuantity)
        {
            ModelState.AddModelError(nameof(Equipment.AvailableStock),
                "Available stock cannot exceed total quantity.");
        }
        else if (unitsOnLoan > 0 &&
                 equipment.AvailableStock > equipment.TotalQuantity - unitsOnLoan)
        {
            ModelState.AddModelError(nameof(Equipment.AvailableStock),
                $"Available stock can be at most {Math.Max(0, equipment.TotalQuantity - unitsOnLoan)}.");
        }

        if (unitsOnLoan > equipment.TotalQuantity)
        {
            ModelState.AddModelError(nameof(Equipment.TotalQuantity),
                $"Total quantity cannot be lower than the {unitsOnLoan} unit(s) on loan.");
        }
    }

    public async Task<IActionResult> Index(string? searchString, int? categoryId)
    {
        var query = _context.Equipments
            .Include(e => e.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            searchString = searchString.Trim();
            query = query.Where(e =>
                e.ItemName.Contains(searchString) ||
                e.AssetTag.Contains(searchString));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(e => e.CategoryId == categoryId.Value);
        }

        ViewData["SearchString"] = searchString;
        ViewData["Categories"] = await CategoryListAsync(categoryId);

        return View(await query.OrderBy(e => e.AssetTag).ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        ViewData["Categories"] = await CategoryListAsync();

        return View(new Equipment
        {
            DateAcquired = DateTime.Today,
            TotalQuantity = 1,
            AvailableStock = 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind(BoundFields)] Equipment equipment)
    {
        equipment.Id = 0;

        await ValidateAsync(equipment, 0);

        if (!ModelState.IsValid)
        {
            ViewData["Categories"] = await CategoryListAsync(equipment.CategoryId);
            return View(equipment);
        }

        _context.Add(equipment);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Equipment {equipment.AssetTag} added.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Equipment?> FindAsync(int id)
    {
        return _context.Equipments
            .Include(e => e.Category)
            .Include(e => e.BorrowRecords)
            .ThenInclude(r => r.Borrower)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<IActionResult> Details(int id)
    {
        var equipment = await FindAsync(id);
        return equipment is null ? NotFound() : View(equipment);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var equipment = await _context.Equipments.FindAsync(id);

        if (equipment is null)
            return NotFound();

        ViewData["Categories"] = await CategoryListAsync(equipment.CategoryId);
        return View(equipment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, [Bind(BoundFields)] Equipment input)
    {
        if (id != input.Id)
            return NotFound();

        var equipment = await _context.Equipments.FindAsync(id);

        if (equipment is null)
            return NotFound();

        var unitsOnLoan = await _context.BorrowRecords
            .Where(r => r.EquipmentId == id && !r.IsReturned)
            .SumAsync(r => r.Quantity);

        await ValidateAsync(input, unitsOnLoan);

        if (ModelState.IsValid)
        {
            _context.Entry(equipment).CurrentValues.SetValues(input);

            try
            {
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Equipment {equipment.AssetTag} updated.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(string.Empty,
                    "The stock changed while you were editing. Reload and try again.");
            }
        }

        ViewData["Categories"] = await CategoryListAsync(input.CategoryId);
        return View(input);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var equipment = await FindAsync(id);
        return equipment is null ? NotFound() : View(equipment);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await FindAsync(id);

        if (equipment is null)
            return NotFound();

        if (equipment.BorrowRecords.Any(r => !r.IsReturned))
        {
            ModelState.AddModelError(string.Empty,
                "This equipment has unreturned borrow records and cannot be deleted.");

            return View("Delete", equipment);
        }

        _context.Remove(equipment);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "The stock changed while deleting. Please try again.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = $"Equipment {equipment.AssetTag} deleted.";
        return RedirectToAction(nameof(Index));
    }
}