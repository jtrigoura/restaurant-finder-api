namespace RestaurantFinder.Api.Models;

/// <summary>A restaurant returned by the API.</summary>
/// <param name="PriceLevel">0 (free) to 4 (very expensive), or null when Google has no price.</param>
public record Restaurant(
    string PlaceId,
    string Name,
    double Latitude,
    double Longitude,
    double? Rating,
    int? PriceLevel,
    string PriceLabel,
    string? PhotoReference,
    string GoogleMapsUrl);
