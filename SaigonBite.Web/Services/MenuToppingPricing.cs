using SaigonBite.Web.Data;

namespace SaigonBite.Web.Services;

public sealed record ResolvedLineTopping(int Id, string Name, decimal ExtraPrice);

public sealed record PricedLine(MenuItem Item, int Quantity, decimal UnitPrice, IReadOnlyList<ResolvedLineTopping> Toppings);

/// <summary>Validates topping picks per menu item and computes BR17 unit price (base + extras).</summary>
public static class MenuToppingPricing
{
    public static (PricedLine? Line, string? Error) PriceLine(
        MenuItem item,
        int quantity,
        IReadOnlyList<int>? toppingIds,
        IReadOnlyDictionary<int, MenuItemTopping> toppingsById)
    {
        var selected = (toppingIds ?? Array.Empty<int>()).Where(id => id > 0).Distinct().ToList();
        var resolved = new List<ResolvedLineTopping>();
        foreach (var id in selected)
        {
            if (!toppingsById.TryGetValue(id, out var top) || top.MenuItemId != item.Id)
                return (null, "One or more toppings are invalid for this item.");
            resolved.Add(new ResolvedLineTopping(top.Id, top.Name, top.ExtraPrice));
        }

        var unit = item.Price + resolved.Sum(t => t.ExtraPrice);
        return (new PricedLine(item, quantity, unit, resolved), null);
    }
}