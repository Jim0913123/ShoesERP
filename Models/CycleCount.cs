using System.ComponentModel.DataAnnotations;

namespace RedondoMvcapp.Models;

public class CycleCount
{
    public const string DailyType = "Daily";
    public const string WeeklyType = "Weekly";
    public const string MonthlyType = "Monthly";
    public const string AnnualType = "Annual";

    public const string DraftStatus = "Draft";
    public const string InProgressStatus = "In Progress";
    public const string PendingReviewStatus = "Pending Review";
    public const string ApprovedStatus = "Approved";
    public const string RejectedStatus = "Rejected";
    public const string PostedStatus = "Posted";

    public static readonly string[] CountTypes = [DailyType, WeeklyType, MonthlyType, AnnualType];
    public static readonly string[] Statuses = [DraftStatus, InProgressStatus, PendingReviewStatus, ApprovedStatus, RejectedStatus, PostedStatus];

    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Count Number")]
    public string CountNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    [Display(Name = "Count Type")]
    public string Type { get; set; } = DailyType;

    [StringLength(80)]
    public string? Warehouse { get; set; }

    [Display(Name = "Location")]
    public int? StockLocationId { get; set; }

    public StockLocation? StockLocation { get; set; }

    [StringLength(120)]
    [Display(Name = "Product Category")]
    public string? ProductCategory { get; set; }

    [StringLength(240)]
    [Display(Name = "Assigned Users")]
    public string? AssignedUsers { get; set; }

    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;

    [Display(Name = "Due Date")]
    public DateTime DueDate { get; set; } = DateTime.UtcNow.Date.AddDays(1);

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = DraftStatus;

    [StringLength(80)]
    public string? CreatedBy { get; set; }

    [StringLength(80)]
    public string? ApprovedBy { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public DateTime? PostedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<CycleCountItem> Items { get; set; } = [];
}

public class CycleCountItem
{
    public const string NotCountedStatus = "Not Counted";
    public const string CountedStatus = "Counted";

    public int Id { get; set; }

    public int CycleCountId { get; set; }

    public CycleCount? CycleCount { get; set; }

    public int ItemId { get; set; }

    public Item? Item { get; set; }

    public int? StockLocationId { get; set; }

    public StockLocation? StockLocation { get; set; }

    public int SystemQuantity { get; set; }

    public int? PhysicalQuantity { get; set; }

    public int VarianceQuantity { get; set; }

    [StringLength(30)]
    public string VarianceCategory { get; set; } = "No Variance";

    [StringLength(30)]
    public string Status { get; set; } = NotCountedStatus;

    [StringLength(300)]
    public string? Remarks { get; set; }

    [StringLength(80)]
    public string? CountedBy { get; set; }

    public DateTime? CountedAt { get; set; }
}

public class CycleCountLog
{
    public int Id { get; set; }

    public int CycleCountId { get; set; }

    public CycleCount? CycleCount { get; set; }

    [Required]
    [StringLength(50)]
    public string Action { get; set; } = string.Empty;

    [StringLength(500)]
    public string? OldValue { get; set; }

    [StringLength(500)]
    public string? NewValue { get; set; }

    [StringLength(80)]
    public string? UserId { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
