using System.ComponentModel.DataAnnotations;

namespace RedondoMvcapp.Models;

public class AuditLog
{
    public int Id { get; set; }

    [StringLength(80)]
    [Display(Name = "User ID")]
    public string? UserId { get; set; }

    [StringLength(80)]
    [Display(Name = "User Name")]
    public string? UserName { get; set; }

    [StringLength(80)]
    [Display(Name = "User Role")]
    public string? UserRole { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Action Type")]
    public string ActionType { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string Module { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Record ID")]
    public string? RecordId { get; set; }

    [StringLength(80)]
    public string? Warehouse { get; set; }

    [Display(Name = "Old Value")]
    public string? OldValue { get; set; }

    [Display(Name = "New Value")]
    public string? NewValue { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [StringLength(80)]
    [Display(Name = "IP Address")]
    public string? IpAddress { get; set; }

    [StringLength(512)]
    [Display(Name = "Device/Browser")]
    public string? DeviceBrowser { get; set; }
}
