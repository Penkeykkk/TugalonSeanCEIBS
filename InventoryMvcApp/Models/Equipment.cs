using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryMvcApp.Models;

public class Equipment
{
    public int Id { get; set; }

    [Required]
    [StringLength(20)]
    [Display(Name = "Asset Tag")]
    public string AssetTag { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Item Name")]
    public string ItemName { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string Brand { get; set; } = string.Empty;

    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    [Range(0, 500000)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Unit Cost (PHP)")]
    public decimal UnitCost { get; set; }

    [Range(1, 500)]
    [Display(Name = "Total Quantity")]
    public int TotalQuantity { get; set; }

    [Range(0, 500)]
    [Display(Name = "Available Stock")]
    public int AvailableStock { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date Acquired")]
    public DateTime DateAcquired { get; set; }

    [Display(Name = "Operational")]
    public bool IsOperational { get; set; } = true;

    public List<BorrowRecord> BorrowRecords { get; set; } = new();
}