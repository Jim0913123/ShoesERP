using System.ComponentModel.DataAnnotations;

namespace RedondoMvcapp.Models;

public class StockMovement
{
    public int Id { get; set; }

    [Required]
    public int ItemId { get; set; }

    public Item? Item { get; set; }

    public int? SupplierId { get; set; }

    public Supplier? Supplier { get; set; }

    [Display(Name = "Warehouse Location")]
    public int? StockLocationId { get; set; }

    public StockLocation? StockLocation { get; set; }

    [Display(Name = "Previous Location")]
    public int? PreviousStockLocationId { get; set; }

    public StockLocation? PreviousStockLocation { get; set; }

    [Display(Name = "Expected Location")]
    public int? ExpectedStockLocationId { get; set; }

    public StockLocation? ExpectedStockLocation { get; set; }

    [StringLength(80)]
    [Display(Name = "Scan Code")]
    public string? ScanCode { get; set; }

    [StringLength(80)]
    [Display(Name = "Moved By")]
    public string? MovedBy { get; set; }

    [StringLength(80)]
    [Display(Name = "Stock In Source")]
    public string? SourceType { get; set; }

    [StringLength(120)]
    [Display(Name = "Customer/Recipient")]
    public string? DestinationRecipient { get; set; }

    [Display(Name = "Misplaced")]
    public bool IsMisplaced { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Transaction Type")]
    public string Type { get; set; } = "Stock In";

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Required]
    [StringLength(120)]
    [Display(Name = "Reference / Dispatch Number")]
    public string Reference { get; set; } = string.Empty;

    [StringLength(200)]
    public string Remarks { get; set; } = string.Empty;

    [Display(Name = "Movement Date")]
    public DateTime MovementDate { get; set; } = DateTime.UtcNow;
}
