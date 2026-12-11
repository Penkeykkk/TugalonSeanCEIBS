using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowersController : Controller
{
    private readonly ApplicationDbContext _context;

    public BorrowersController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var borrowers = await _context.Borrowers
            .Include(b => b.BorrowRecords)
            .OrderBy(b => b.FullName)
            .ToListAsync();

        return View(borrowers);
    }

    public IActionResult Create()
    {
        return View(new Borrower());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("FullName,IdNumber")] Borrower borrower)
    {
        await ValidateAsync(borrower);

        if (!ModelState.IsValid)
            return View(borrower);

        _context.Add(borrower);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Borrower \"{borrower.FullName}\" registered.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var borrower = await FindAsync(id);
        return borrower is null ? NotFound() : View(borrower);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var borrower = await _context.Borrowers.FindAsync(id);
        return borrower is null ? NotFound() : View(borrower);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, [Bind("Id,FullName,IdNumber")] Borrower input)
    {
        if (id != input.Id)
            return NotFound();

        var borrower = await _context.Borrowers.FindAsync(id);
        if (borrower is null)
            return NotFound();

        await ValidateAsync(input);

        if (!ModelState.IsValid)
            return View(input);

        borrower.FullName = input.FullName;
        borrower.IdNumber = input.IdNumber;

        await _context.SaveChangesAsync();

        TempData["Success"] = $"Borrower \"{borrower.FullName}\" updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var borrower = await FindAsync(id);
        return borrower is null ? NotFound() : View(borrower);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var borrower = await FindAsync(id);
        if (borrower is null)
            return NotFound();

        if (borrower.BorrowRecords.Any(r => !r.IsReturned))
        {
            ModelState.AddModelError(
                string.Empty,
                "This borrower has unreturned items and cannot be deleted.");

            return View("Delete", borrower);
        }

        _context.Remove(borrower);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Borrower \"{borrower.FullName}\" deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateAsync(Borrower borrower)
    {
        borrower.FullName = borrower.FullName?.Trim() ?? string.Empty;
        borrower.IdNumber = borrower.IdNumber?.Trim() ?? string.Empty;

        if (await _context.Borrowers.AnyAsync(b =>
            b.Id != borrower.Id && b.IdNumber == borrower.IdNumber))
        {
            ModelState.AddModelError(
                nameof(Borrower.IdNumber),
                "This ID number is already registered.");
        }
    }

    private Task<Borrower?> FindAsync(int id)
    {
        return _context.Borrowers
            .Include(b => b.BorrowRecords)
            .ThenInclude(r => r.Equipment)
            .FirstOrDefaultAsync(b => b.Id == id);
    }
}