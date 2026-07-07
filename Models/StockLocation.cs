using System.ComponentModel.DataAnnotations;

namespace RedondoMvcapp.Models;

public class StockLocation
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Warehouse { get; set; } = "Warehouse A";

    [Required]
    [StringLength(50)]
    public string Zone { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Aisle { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Rack { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Shelf { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Display(Name = "Bin Location")]
    public string Bin { get; set; } = string.Empty;

    [StringLength(30)]
    public string Status { get; set; } = "Active";

    [Range(1, int.MaxValue)]
    public int Capacity { get; set; } = 100;

    [Display(Name = "Warehouse Place")]
    public string FullName => string.IsNullOrWhiteSpace(Zone) ? Warehouse : $"{Warehouse} / {Zone}";
}
