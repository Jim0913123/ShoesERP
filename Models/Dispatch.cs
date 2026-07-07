using System.ComponentModel.DataAnnotations;

namespace RedondoMvcapp.Models;

public class Dispatch
{
    public const string PendingStatus = "Pending";
    public const string ApprovedStatus = "Approved";
    public const string PickingStatus = "Picking";
    public const string PackingStatus = "Packing";
    public const string ReadyForDispatchStatus = "Ready for Dispatch";
    public const string InTransitStatus = "In Transit";
    public const string DeliveredStatus = "Delivered";
    public const string ReturnedStatus = "Returned";
    public const string RejectedStatus = "Rejected";
    public const string CancelledStatus = "Cancelled";

    public static readonly string[] DeliveryStatuses =
    [
        PendingStatus,
        ApprovedStatus,
        PickingStatus,
        PackingStatus,
        ReadyForDispatchStatus,
        InTransitStatus,
        DeliveredStatus,
        ReturnedStatus,
        RejectedStatus,
        CancelledStatus
    ];

    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    [Display(Name = "Customer/Order Reference")]
    public string CustomerReference { get; set; } = string.Empty;

    [StringLength(40)]
    [Display(Name = "Tracking Number")]
    public string? TrackingNumber { get; set; }

    [Required]
    [StringLength(120)]
    [Display(Name = "Recipient Name")]
    public string? RecipientName { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Recipient Contact")]
    public string? RecipientContact { get; set; }

    [Required]
    [StringLength(240)]
    [Display(Name = "Delivery Address")]
    public string? DeliveryAddress { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Service Type")]
    public string? ServiceType { get; set; } = "Standard Delivery";

    [StringLength(40)]
    [Display(Name = "Shipping Method")]
    public string? ShippingMethod { get; set; } = "Standard Shipping";

    [StringLength(40)]
    [Display(Name = "Payment Mode")]
    public string? PaymentMode { get; set; } = "Prepaid";

    [Range(0, 999999)]
    [Display(Name = "COD Amount")]
    public decimal CodAmount { get; set; }

    [StringLength(160)]
    [Display(Name = "Last Scan")]
    public string? LastScan { get; set; } = "Ready for booking";

    [StringLength(80)]
    [Display(Name = "Assigned Picker")]
    public string? AssignedPicker { get; set; }

    [StringLength(80)]
    [Display(Name = "Assigned Packer")]
    public string? AssignedPacker { get; set; }

    [StringLength(80)]
    [Display(Name = "Barcode / Scan Code")]
    public string? Barcode { get; set; }

    [Display(Name = "Pick Confirmed")]
    public bool IsPickConfirmed { get; set; }

    [Range(0, 100)]
    [Display(Name = "Pick Accuracy")]
    public decimal PickAccuracyRate { get; set; }

    [Display(Name = "Packing Verified")]
    public bool IsPackingVerified { get; set; }

    [Range(0, 9999)]
    [Display(Name = "Package Weight (kg)")]
    public decimal PackageWeightKg { get; set; }

    [StringLength(120)]
    [Display(Name = "Packaging Materials")]
    public string? PackagingMaterials { get; set; }

    [StringLength(240)]
    [Display(Name = "Packing Checklist")]
    public string? PackingChecklist { get; set; }

    [Display(Name = "Label Printed")]
    public bool IsLabelPrinted { get; set; }

    [StringLength(80)]
    [Display(Name = "Vehicle")]
    public string? VehicleAssignment { get; set; }

    [StringLength(80)]
    [Display(Name = "Driver")]
    public string? DriverAssignment { get; set; }

    [StringLength(160)]
    [Display(Name = "Route Plan")]
    public string? RoutePlan { get; set; }

    [Display(Name = "Delivery Schedule")]
    public DateTime? DeliverySchedule { get; set; }

    [StringLength(240)]
    [Display(Name = "Delivery Notes")]
    public string? DeliveryNotes { get; set; }

    [StringLength(120)]
    [Display(Name = "GPS Location")]
    public string? GpsLocation { get; set; }

    [StringLength(160)]
    [Display(Name = "Customer Notification")]
    public string? CustomerNotification { get; set; }

    [Display(Name = "Delivery Confirmed")]
    public bool IsDeliveryConfirmed { get; set; }

    [Display(Name = "POD Signature")]
    public bool HasDigitalSignature { get; set; }

    [StringLength(160)]
    [Display(Name = "Photo Proof")]
    public string? PhotoProofReference { get; set; }

    [Display(Name = "Delivery Timestamp")]
    public DateTime? DeliveryTimestamp { get; set; }

    [StringLength(120)]
    [Display(Name = "Customer Confirmation")]
    public string? CustomerConfirmation { get; set; }

    [StringLength(160)]
    [Display(Name = "Return Reason")]
    public string? ReturnReason { get; set; }

    [Display(Name = "Damaged Goods")]
    public bool HasDamagedGoods { get; set; }

    [Display(Name = "Restocked")]
    public bool IsRestocked { get; set; }

    [Range(0, 999999)]
    [Display(Name = "Dispatch Cost")]
    public decimal DispatchCost { get; set; }

    [Display(Name = "Approved At")]
    public DateTime? ApprovedAt { get; set; }

    [Display(Name = "Cancelled At")]
    public DateTime? CancelledAt { get; set; }

    [Display(Name = "Stock Reserved")]
    public bool IsStockReserved { get; set; }

    [Display(Name = "Stock Deducted")]
    public bool IsStockDeducted { get; set; }

    [Required]
    public int ItemId { get; set; }

    public Item? Item { get; set; }

    [Display(Name = "Warehouse Location")]
    public int? StockLocationId { get; set; }

    public StockLocation? StockLocation { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Delivery Status")]
    public string DeliveryStatus { get; set; } = PendingStatus;

    [Display(Name = "Dispatch Date")]
    public DateTime DispatchDate { get; set; } = DateTime.UtcNow;

    [Display(Name = "Estimated Delivery")]
    public DateTime? EstimatedDeliveryDate { get; set; }
}
