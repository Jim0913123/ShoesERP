using Microsoft.AspNetCore.Mvc;
using RedondoMvcapp.Models;

namespace RedondoMvcapp.Controllers;

public class ModulesController : Controller
{
    public IActionResult Locations()
    {
        return View("Module", new ModulePageViewModel
        {
            Title = "Stock Location Management",
            Description = "Organize warehouse storage by zones, racks, shelves, and bin locations.",
            Features =
            [
                "Warehouse zones",
                "Warehouse places",
                "Storage capacity",
                "Location status",
                "Example: Warehouse A / Receiving Area"
            ]
        });
    }

    public IActionResult Stock()
    {
        return View("Module", new ModulePageViewModel
        {
            Title = "Stock In",
            Description = "Receive inventory into warehouse locations and track inbound movement history.",
            Features =
            [
                "Receive shoes from supplier",
                "Receive purchase order deliveries",
                "Receive returned items",
                "Track stock-in movement history",
                "Record stock-in dates",
                "Connect movement records to item SKUs"
            ]
        });
    }

    public IActionResult Suppliers()
    {
        return View("Module", new ModulePageViewModel
        {
            Title = "Supplier Management",
            Description = "Manage supplier details and the brands or items each supplier provides.",
            Features =
            [
                "Supplier name",
                "Contact person",
                "Phone and email",
                "Address",
                "Supplied brands and items"
            ]
        });
    }

    public IActionResult Dispatch()
    {
        return View("Module", new ModulePageViewModel
        {
            Title = "Dispatch Management",
            Description = "Track outgoing shoes by customer or order reference and delivery status.",
            Features =
            [
                "Customer or order reference",
                "Items dispatched",
                "Quantity",
                "Delivery status",
                "Dispatch date"
            ]
        });
    }

    public IActionResult Adjustments()
    {
        return View("Module", new ModulePageViewModel
        {
            Title = "Inventory Adjustment",
            Description = "Record damaged stock, lost stock, manual corrections, and adjustment reasons.",
            Features =
            [
                "Damaged stock",
                "Lost stock",
                "Manual correction",
                "Reason for adjustment",
                "Adjustment audit trail"
            ]
        });
    }

    public IActionResult Reports()
    {
        return View("Module", new ModulePageViewModel
        {
            Title = "Reports",
            Description = "Generate operational reports for inventory, suppliers, stock movement, and dispatch.",
            Features =
            [
                "Filter reports by date, item, supplier, and status",
                "Export-ready warehouse summaries",
                "Low stock monitoring",
                "Movement and dispatch visibility"
            ],
            Reports =
            [
                "Stock report",
                "Low stock report",
                "Supplier report",
                "Stock movement report",
                "Dispatch report"
            ]
        });
    }
}
