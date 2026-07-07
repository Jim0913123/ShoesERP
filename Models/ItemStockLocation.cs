using System.ComponentModel.DataAnnotations;

namespace RedondoMvcapp.Models;

public class ItemStockLocation
{
    public int Id { get; set; }

    [Required]
    public int ItemId { get; set; }

    public Item? Item { get; set; }

    [Required]
    [Display(Name = "Warehouse Location")]
    public int StockLocationId { get; set; }

    public StockLocation? StockLocation { get; set; }

    [Range(0, int.MaxValue)]
    public int Quantity { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
