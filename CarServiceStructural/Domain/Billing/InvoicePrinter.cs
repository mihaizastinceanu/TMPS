using System.Text;
using CarServiceStructural.Domain.Models;

namespace CarServiceStructural.Domain.Billing;

/// <summary>
/// Prints the invoice text for a finished order. One of the subsystems behind the service desk facade.
/// </summary>
public class InvoicePrinter
{
    public string Print(ServiceOrder order)
    {
        var text = new StringBuilder();
        text.AppendLine($"Invoice for order #{order.Number}, {order.Vehicle.DisplayName}, {order.Vehicle.OwnerName}");
        foreach (var item in order.Items)
            text.AppendLine($"  {item.Description,-62} {item.Price,10:F2} MDL");
        if (order.IsUrgent)
            text.AppendLine($"  {"Urgent fee +" + ServiceOrder.UrgentFeePercent + "%",-62}");
        text.Append($"  {"TOTAL",-62} {order.TotalCost,10:F2} MDL");
        return text.ToString();
    }
}
