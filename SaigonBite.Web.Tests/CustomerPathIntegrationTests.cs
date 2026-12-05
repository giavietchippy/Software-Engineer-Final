using System.Net;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Core;
using SaigonBite.Core.Payments;
using SaigonBite.Web.Data;

namespace SaigonBite.Web.Tests;

/// <summary>
/// Review item 5: full customer path through WebApplicationFactory. No skips, no fallback to
/// direct service calls: login -> cart -> checkout -> preview -> place -> assert the saved row.
/// </summary>
public sealed class CustomerPathIntegrationTests : IDisposable
{
    private static readonly DateTimeOffset FixedClock =
        new(2026, 11, 26, 15, 0, 0, TimeSpan.FromHours(7));

    private readonly WebTestHarness _harness = new(FixedClock);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task Local_customer_previews_and_places_the_205000_cod_order()
    {
        using var client = await WebForms.LoginAsync(_harness, "0912345678", "Local@123");

        // Hub -> menu -> cart, mirroring the browser form (two lines, quantity two each).
        var menuToken = await WebForms.TokenFromAsync(client, "/Order/Menu?hubId=1");
        var cart = await client.PostAsync("/Order/Cart", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("hubId", "1"),
            new KeyValuePair<string, string>("itemIds", "2"),
            new KeyValuePair<string, string>("itemIds", "5"),
            new KeyValuePair<string, string>("quantities", "2"),
            new KeyValuePair<string, string>("quantities", "2"),
            new KeyValuePair<string, string>("__RequestVerificationToken", menuToken)
        }));
        Assert.Equal(HttpStatusCode.Found, cart.StatusCode);

        var checkoutUrl = cart.Headers.Location?.ToString() ?? string.Empty;
        Assert.Contains("/Order/Checkout", checkoutUrl);

        var checkoutPage = await client.GetAsync(checkoutUrl);
        var checkoutHtml = await checkoutPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, checkoutPage.StatusCode);
        Assert.Contains("Com Tam", checkoutHtml);
        Assert.Contains("Che Ba Mau", checkoutHtml);
        Assert.Contains("205,000", checkoutHtml);

        // Preview is a POST but writes nothing.
        var previewToken = WebForms.Token(checkoutHtml);
        Assert.Contains("3.2 km", checkoutHtml);
        var ticket = WebForms.Ticket(checkoutHtml);
        var preview = await client.PostAsync("/Order/Preview",
            WebForms.CheckoutPost(previewToken, distanceTicket: ticket));
        var previewHtml = await preview.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Contains("205,000", previewHtml);
        Assert.Contains("3.2 km", previewHtml); // Apply voucher keeps the same distance

        // Place uses the same server-calculated total and redirects to tracking.
        var placeToken = WebForms.Token(previewHtml);
        var place = await client.PostAsync("/Order/Place",
            WebForms.CheckoutPost(placeToken, distanceTicket: WebForms.Ticket(previewHtml)));
        Assert.Equal(HttpStatusCode.Found, place.StatusCode);
        Assert.Contains("/Order/Track/", place.Headers.Location?.ToString() ?? string.Empty);

        var track = await client.GetAsync(place.Headers.Location);
        var trackHtml = await track.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, track.StatusCode);
        Assert.Contains("Placed", trackHtml);
        Assert.Contains("205,000", trackHtml);
        Assert.Contains("3.2 km", trackHtml);

        using var db = _harness.NewContext();
        var localId = await db.Users.Where(u => u.Identifier == "0912345678")
            .Select(u => u.Id).SingleAsync();
        var saved = await db.Orders
            .Include(o => o.Lines)
            .Include(o => o.Payments)
            .Include(o => o.StatusHistory)
            .SingleAsync();

        Assert.Equal(localId, saved.CustomerId);
        Assert.Equal(OrderStatus.Placed, saved.Status);
        Assert.Equal(1, saved.HubId);
        Assert.Contains("District 1", saved.DeliveryAddress);
        Assert.Equal(3.2m, saved.SnapshotDistanceKm);
        Assert.Equal(new DateTime(2026, 11, 26, 15, 0, 0), saved.PlacedAt);
        Assert.Equal(200_000m, saved.Subtotal);
        Assert.Equal(20_000m, saved.QuietDiscount);
        Assert.Equal(25_000m, saved.DeliveryFee);
        Assert.Equal(0m, saved.RushSurcharge);
        Assert.Equal(0m, saved.RainSurcharge);
        Assert.Equal(205_000m, saved.Total);

        var lines = saved.Lines.OrderBy(l => l.MenuItemId).ToList();
        Assert.Equal(2, lines.Count);
        Assert.Equal(2, lines[0].MenuItemId);
        Assert.Equal(2, lines[0].Quantity);
        Assert.Equal(60_000m, lines[0].UnitPrice);
        Assert.Equal(5, lines[1].MenuItemId);
        Assert.Equal(2, lines[1].Quantity);
        Assert.Equal(40_000m, lines[1].UnitPrice);

        var payment = Assert.Single(saved.Payments);
        Assert.Equal(PaymentMethod.Cod, payment.Method);
        Assert.Equal(205_000m, payment.Amount);

        var history = Assert.Single(saved.StatusHistory);
        Assert.Equal(OrderStatus.Placed, history.ToStatus);
        Assert.Equal(localId, history.ActorUserId);
    }

    [Fact]
    public async Task Zero_checkout_quantity_removes_the_line()
    {
        using var client = await WebForms.LoginAsync(_harness, "0912345678", "Local@123");
        var menuToken = await WebForms.TokenFromAsync(client, "/Order/Menu?hubId=1");
        var cart = await client.PostAsync("/Order/Cart", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("hubId", "1"),
            new KeyValuePair<string, string>("cartLinesJson", "[{\"menuItemId\":2,\"quantity\":2,\"toppingIds\":[4]}]"),
            new KeyValuePair<string, string>("__RequestVerificationToken", menuToken)
        }));
        Assert.Equal(HttpStatusCode.Found, cart.StatusCode);

        var checkout = await client.GetAsync(cart.Headers.Location);
        var checkoutHtml = await checkout.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, checkout.StatusCode);

        var previewFields = new Dictionary<string, string>
        {
            ["HubId"] = "1",
            ["Lines[0].MenuItemId"] = "2",
            ["Lines[0].Name"] = "Com Tam",
            ["Lines[0].Category"] = "Rice",
            ["Lines[0].UnitPrice"] = "60000",
            ["Lines[0].Quantity"] = "0",
            ["Lines[0].ToppingIdsCsv"] = "4",
            ["District"] = "District 1",
            ["DeliveryAddress"] = "10 Nguyen Hue, District 1",
            ["PaymentMethod"] = "Cod",
            ["DistanceTicket"] = WebForms.Ticket(checkoutHtml),
            ["__RequestVerificationToken"] = WebForms.Token(checkoutHtml)
        };

        var preview = await client.PostAsync("/Order/Preview", new FormUrlEncodedContent(previewFields));
        var previewHtml = await preview.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.DoesNotContain("data-checkout-line", previewHtml);
        Assert.Contains("sb-empty", previewHtml);
    }

    [Fact]
    public async Task Menu_quantity_and_topping_changes_replace_checkout_cart()
    {
        using var client = await WebForms.LoginAsync(_harness, "0912345678", "Local@123");
        var menuToken = await WebForms.TokenFromAsync(client, "/Order/Menu?hubId=1");

        var firstCart = await client.PostAsync("/Order/Cart", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("hubId", "1"),
            new KeyValuePair<string, string>("cartLinesJson", "[{\"menuItemId\":2,\"quantity\":1,\"toppingIds\":[]}]"),
            new KeyValuePair<string, string>("__RequestVerificationToken", menuToken)
        }));
        Assert.Equal(HttpStatusCode.Found, firstCart.StatusCode);

        var firstCheckout = await client.GetAsync(firstCart.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, firstCheckout.StatusCode);

        var menuTokenAgain = await WebForms.TokenFromAsync(client, "/Order/Menu?hubId=1");
        var changedCart = await client.PostAsync("/Order/Cart", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("hubId", "1"),
            new KeyValuePair<string, string>("cartLinesJson", "[{\"menuItemId\":2,\"quantity\":3,\"toppingIds\":[4,5]}]"),
            new KeyValuePair<string, string>("__RequestVerificationToken", menuTokenAgain)
        }));
        Assert.Equal(HttpStatusCode.Found, changedCart.StatusCode);

        var changedCheckout = await client.GetAsync(changedCart.Headers.Location);
        var html = await changedCheckout.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, changedCheckout.StatusCode);
        Assert.Contains("name=\"Lines[0].Quantity\" value=\"3\"", html);
        Assert.Contains("value=\"4,5\"", html);
    }

    [Fact]
    public async Task Returning_to_menu_after_checkout_preview_restores_modified_quantity_and_toppings()
    {
        using var client = await WebForms.LoginAsync(_harness, "0912345678", "Local@123");
        var menuToken = await WebForms.TokenFromAsync(client, "/Order/Menu?hubId=1");
        var cart = await client.PostAsync("/Order/Cart", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("hubId", "1"),
            new KeyValuePair<string, string>("itemIds", "2"),
            new KeyValuePair<string, string>("quantities", "1"),
            new KeyValuePair<string, string>("__RequestVerificationToken", menuToken)
        }));
        Assert.Equal(HttpStatusCode.Found, cart.StatusCode);

        var checkout = await client.GetAsync(cart.Headers.Location);
        var checkoutHtml = await checkout.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, checkout.StatusCode);

        var previewFields = new Dictionary<string, string>
        {
            ["HubId"] = "1",
            ["Lines[0].MenuItemId"] = "2",
            ["Lines[0].Name"] = "Com Tam",
            ["Lines[0].Category"] = "Rice",
            ["Lines[0].UnitPrice"] = "60000",
            ["Lines[0].Quantity"] = "3",
            ["Lines[0].ToppingIdsCsv"] = "4,5",
            ["District"] = "District 1",
            ["DeliveryAddress"] = "10 Nguyen Hue, District 1",
            ["HotelName"] = "",
            ["RoomNumber"] = "",
            ["VoucherCode"] = "",
            ["PaymentMethod"] = "Cod",
            ["DistanceTicket"] = WebForms.Ticket(checkoutHtml),
            ["__RequestVerificationToken"] = WebForms.Token(checkoutHtml)
        };

        var preview = await client.PostAsync("/Order/Preview", new FormUrlEncodedContent(previewFields));
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);

        var menu = await client.GetAsync("/Order/Menu?hubId=1");
        var menuHtml = await menu.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, menu.StatusCode);
        Assert.Contains("id=\"sb-menu-restored-cart\"", menuHtml);
        Assert.Contains("\"MenuItemId\":2", menuHtml);
        Assert.Contains("\"Quantity\":3", menuHtml);
        Assert.Contains("\"ToppingIds\":[4,5]", menuHtml);
    }

    [Fact]
    public async Task Returning_to_menu_and_checkout_restores_voucher_shipper_tip_and_address()
    {
        using var client = await WebForms.LoginAsync(_harness, "0912345678", "Local@123");
        var menuToken = await WebForms.TokenFromAsync(client, "/Order/Menu?hubId=1");
        var cart = await client.PostAsync("/Order/Cart", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("hubId", "1"),
            new KeyValuePair<string, string>("itemIds", "2"),
            new KeyValuePair<string, string>("quantities", "2"),
            new KeyValuePair<string, string>("__RequestVerificationToken", menuToken)
        }));
        Assert.Equal(HttpStatusCode.Found, cart.StatusCode);

        var checkout = await client.GetAsync(cart.Headers.Location);
        var checkoutHtml = await checkout.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, checkout.StatusCode);

        var returnFields = new Dictionary<string, string>
        {
            ["HubId"] = "1",
            ["District"] = "District 2",
            ["DeliveryAddress"] = "Saved checkout address",
            ["HotelName"] = "",
            ["RoomNumber"] = "",
            ["VoucherCode"] = "P10",
            ["PaymentMethod"] = "Cod",
            ["SuggestedShipperId"] = "5",
            ["ShipperTip"] = "7000",
            ["Lines[0].MenuItemId"] = "2",
            ["Lines[0].Quantity"] = "2",
            ["Lines[0].ToppingIdsCsv"] = "4",
            ["DistanceTicket"] = WebForms.Ticket(checkoutHtml),
            ["__RequestVerificationToken"] = WebForms.Token(checkoutHtml)
        };

        var returned = await client.PostAsync("/Order/ReturnToMenu", new FormUrlEncodedContent(returnFields));
        Assert.Equal(HttpStatusCode.Found, returned.StatusCode);
        Assert.Contains("/Order/Menu?hubId=1", returned.Headers.Location?.ToString() ?? string.Empty);

        var reopened = await client.GetAsync("/Order/Checkout?hubId=1");
        var reopenedHtml = await reopened.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, reopened.StatusCode);
        Assert.Contains("Saved checkout address", reopenedHtml);
        Assert.Contains("value=\"P10\"", reopenedHtml);
        Assert.Contains("value=\"7000\"", reopenedHtml);
        Assert.Contains("value=\"5\"", reopenedHtml);
        Assert.Contains("District 2", reopenedHtml);
    }

    [Fact]
    public async Task Checkout_lists_only_BR13_payment_methods_for_local_and_tourist()
    {
        static async Task<string> CheckoutHtmlAfterCartAsync(WebTestHarness harness, string identifier, string password)
        {
            using var client = await WebForms.LoginAsync(harness, identifier, password);
            var menuToken = await WebForms.TokenFromAsync(client, "/Order/Menu?hubId=1");
            var cart = await client.PostAsync("/Order/Cart", new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("hubId", "1"),
                new KeyValuePair<string, string>("itemIds", "2"),
                new KeyValuePair<string, string>("quantities", "2"),
                new KeyValuePair<string, string>("__RequestVerificationToken", menuToken)
            }));
            Assert.Equal(HttpStatusCode.Found, cart.StatusCode);
            var checkout = await client.GetAsync(cart.Headers.Location!);
            Assert.Equal(HttpStatusCode.OK, checkout.StatusCode);
            return await checkout.Content.ReadAsStringAsync();
        }

        var localHtml = await CheckoutHtmlAfterCartAsync(_harness, "0912345678", "Local@123");
        Assert.Contains("pay-Momo", localHtml);
        Assert.Contains("pay-VnPay", localHtml);
        Assert.DoesNotContain("pay-ApplePay", localHtml);
        Assert.DoesNotContain("pay-PayPal", localHtml);

        var touristHtml = await CheckoutHtmlAfterCartAsync(_harness, "A1234567", "Tourist@123");
        Assert.Contains("pay-ApplePay", touristHtml);
        Assert.Contains("pay-PayPal", touristHtml);
        Assert.DoesNotContain("pay-Momo", touristHtml);
        Assert.DoesNotContain("pay-VnPay", touristHtml);
    }
}
