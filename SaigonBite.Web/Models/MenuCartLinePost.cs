namespace SaigonBite.Web.Models;

/// <summary>One priced line in the menu → checkout hand-off (same toppings merged client-side).</summary>
public sealed class MenuCartLinePost
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
    public int[] ToppingIds { get; set; } = Array.Empty<int>();
}