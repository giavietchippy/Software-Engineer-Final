namespace SaigonBite.Web.Services;

/// <summary>Source of randomness, injected so tests can replace it with a fixed value.</summary>
public interface IRandomSource
{
    /// <summary>A value in [0.0, 1.0).</summary>
    double NextDouble();
}

public sealed class SystemRandomSource : IRandomSource
{
    public double NextDouble() => Random.Shared.NextDouble(); // thread-safe
}

/// <summary>A-06: simulated hub-to-address distance. Replace this one class for a real map API.</summary>
public interface IDistanceService
{
    decimal GetDistanceKm(int hubId, string district);
}

/// <summary>
/// Simulated delivery distance in [MinKm, MaxKm] km, rounded to 1 decimal.
/// Known hub + district pairs use a fixed table (checkout district actually changes km and fee).
/// Unknown pairs fall back to a random draw in [MinKm, MaxKm] via <see cref="IRandomSource"/>.
/// Callers must draw once per checkout and keep it (see <see cref="CheckoutDistanceService"/>).
/// </summary>
public sealed class DistanceService : IDistanceService
{
    public const decimal MinKm = 0.5m;
    public const decimal MaxKm = 10.0m; // equals PricingService.MaxDistanceKm (BR2)

    private static readonly IReadOnlyDictionary<(int HubId, string District), decimal> SimulatedKm =
        new Dictionary<(int, string), decimal>(StringTupleIgnoreCaseComparer.Instance)
        {
            [(1, "District 1")] = 3.2m,
            [(1, "District 2")] = 6.4m,
            [(1, "Binh Thanh")] = 2.8m,
            [(1, "Thu Duc")] = 7.5m,
            [(1, "District 7")] = 4.1m,
            [(2, "District 1")] = 5.6m,
            [(2, "District 2")] = 6.2m,
            [(2, "Binh Thanh")] = 1.4m,
            [(2, "Thu Duc")] = 6.8m,
            [(2, "District 7")] = 5.0m,
            [(3, "District 1")] = 8.2m,
            [(3, "District 2")] = 7.0m,
            [(3, "Binh Thanh")] = 5.5m,
            [(3, "Thu Duc")] = 1.6m,
            [(3, "District 7")] = 6.3m,
        };

    private readonly IRandomSource _random;

    public DistanceService(IRandomSource random) => _random = random;

    public decimal GetDistanceKm(int hubId, string district)
    {
        var key = NormalizeDistrict(district);
        if (SimulatedKm.TryGetValue((hubId, key), out var tableKm))
            return tableKm;

        var fraction = Math.Clamp(_random.NextDouble(), 0.0, 1.0);
        var km = MinKm + (decimal)fraction * (MaxKm - MinKm);
        return Math.Clamp(Math.Round(km, 1, MidpointRounding.AwayFromZero), MinKm, MaxKm);
    }

    internal static string NormalizeDistrict(string district) =>
        (district ?? string.Empty).Trim();

    private sealed class StringTupleIgnoreCaseComparer : IEqualityComparer<(int HubId, string District)>
    {
        public static readonly StringTupleIgnoreCaseComparer Instance = new();

        public bool Equals((int HubId, string District) x, (int HubId, string District) y) =>
            x.HubId == y.HubId
            && StringComparer.OrdinalIgnoreCase.Equals(
                NormalizeDistrict(x.District), NormalizeDistrict(y.District));

        public int GetHashCode((int HubId, string District) obj) =>
            HashCode.Combine(obj.HubId,
                StringComparer.OrdinalIgnoreCase.GetHashCode(NormalizeDistrict(obj.District)));
    }
}