using System.ComponentModel.DataAnnotations;

namespace RedondoMvcapp.Models;

public class InventoryAdjustment
{
    public const string StockIncreaseType = "Stock Increase";
    public const string StockDecreaseType = "Stock Decrease";
    public const string DamagedItemsType = "Damaged Items";
    public const string LostItemsType = "Lost Items";
    public const string ExpiredItemsType = "Expired Items";
    public const string FoundInventoryType = "Found Inventory";
    public const string CycleCountAdjustmentType = "Cycle Count Adjustment";
    public const string AuditAdjustmentType = "Audit Adjustment";

    public const string DraftStatus = "Draft";
    public const string PendingApprovalStatus = "Pending Approval";
    public const string ApprovedStatus = "Approved";
    public const string RejectedStatus = "Rejected";

    public static readonly string[] AdjustmentTypes =
    [
        StockIncreaseType,
        StockDecreaseType,
        DamagedItemsType,
        LostItemsType,
        ExpiredItemsType,
        FoundInventoryType,
        CycleCountAdjustmentType,
        AuditAdjustmentType
    ];

    public static readonly string[] ApprovalStatuses =
    [
        DraftStatus,
        PendingApprovalStatus,
        ApprovedStatus,
        RejectedStatus
    ];

    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Adjustment Number")]
    public string AdjustmentNumber { get; set; } = string.Empty;

    [Required]
    public int ItemId { get; set; }

    public Item? Item { get; set; }

    [Display(Name = "Warehouse Location")]
    public int? StockLocationId { get; set; }

    public StockLocation? StockLocation { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Adjustment Type")]
    public string Type { get; set; } = CycleCountAdjustmentType;

    [Range(0, int.MaxValue)]
    [Display(Name = "Current System Quantity")]
    public int SystemQuantity { get; set; }

    [Range(0, int.MaxValue)]
    [Display(Name = "Physical Count Quantity")]
    public int PhysicalQuantity { get; set; }

    [Display(Name = "Adjustment Quantity")]
    public int AdjustmentQuantity { get; set; }

    [Required]
    [StringLength(200)]
    [Display(Name = "Reason for Adjustment")]
    public string Reason { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Remarks / Notes")]
    public string? Remarks { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Approval Status")]
    public string Status { get; set; } = DraftStatus;

    [StringLength(80)]
    [Display(Name = "Created By")]
    public string? CreatedBy { get; set; }

    [StringLength(80)]
    [Display(Name = "Approved By")]
    public string? ApprovedBy { get; set; }

    [Display(Name = "Approved At")]
    public DateTime? ApprovedAt { get; set; }

    [Display(Name = "Created At")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Updated At")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Adjustment Date")]
    public DateTime AdjustmentDate { get; set; } = DateTime.UtcNow;

    [Display(Name = "New Quantity")]
    public int NewQuantity
    {
        get => PhysicalQuantity;
        set => PhysicalQuantity = value;
    }
}

public class InventoryAdjustmentLog
{
    public int Id { get; set; }

    public int AdjustmentId { get; set; }

    public InventoryAdjustment? Adjustment { get; set; }

    [Required]
    [StringLength(40)]
    public string Action { get; set; } = string.Empty;

    [StringLength(500)]
    public string? OldValue { get; set; }

    [StringLength(500)]
    public string? NewValue { get; set; }

    [StringLength(80)]
    public string? UserId { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
