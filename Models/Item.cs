using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RedondoMvcapp.Models;

public class Item
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    [Display(Name = "Shoe Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(40)]
    public string SKU { get; set; } = string.Empty;

    [StringLength(80)]
    public string Barcode { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string Brand { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string Category { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string Size { get; set; } = string.Empty;

    [Required]
    [StringLength(40)]
    public string Color { get; set; } = string.Empty;

    [Range(0, 999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(0, int.MaxValue)]
    [Display(Name = "Reorder Level")]
    public int ReorderLevel { get; set; }

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = "Active";

    [Display(Name = "Created At")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Current Location")]
    public int? CurrentStockLocationId { get; set; }

    public StockLocation? CurrentStockLocation { get; set; }

    [Display(Name = "Last Movement")]
    public DateTime? LastMovementAt { get; set; }

    [StringLength(80)]
    [Display(Name = "Last Moved By")]
    public string? LastMovedBy { get; set; }

    [NotMapped]
    public bool IsLowStock => Quantity <= ReorderLevel;
}
