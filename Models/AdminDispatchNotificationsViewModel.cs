namespace RedondoMvcapp.Models;

public class AdminDispatchNotificationsViewModel
{
    public int PendingCount { get; set; }

    public List<AdminDispatchNotificationItem> RecentRequests { get; set; } = [];
}

public class AdminDispatchNotificationItem
{
    public int Id { get; set; }

    public string CustomerReference { get; set; } = string.Empty;

    public string? RecipientName { get; set; }

    public string? ItemName { get; set; }

    public int Quantity { get; set; }

    public DateTime DispatchDate { get; set; }
}
