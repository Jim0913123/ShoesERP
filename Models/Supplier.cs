using System.ComponentModel.DataAnnotations;

namespace RedondoMvcapp.Models;

public class Supplier
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Contact Person")]
    public string ContactPerson { get; set; } = string.Empty;

    [StringLength(40)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [StringLength(200)]
    public string Address { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Supplied Brands/Items")]
    public string SuppliedItems { get; set; } = string.Empty;
}
