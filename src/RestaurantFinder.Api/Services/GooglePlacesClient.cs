using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using RestaurantFinder.Api.Models;

namespace RestaurantFinder.Api.Services;

public class GooglePlacesOptions
{
    public const string Section = "GooglePlaces";

    public string ApiKey { get; set; } = "";
}

/// <summary>Finds restaurants with the Google Places Nearby Search API.</summary>
public class GooglePlacesClient(
    HttpClient http, IOptions<GooglePlacesOptions> options, ILogger<GooglePlacesClient> logger) : IRestaurantSearch
{
    public async Task<IReadOnlyList<Restaurant>> SearchAsync(
        RestaurantQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.ApiKey))
        {
            throw new RestaurantSearchException("The Google Places API key is not configured.");
        }

        SearchResponse? body;
        try
        {
            using var response = await http.GetAsync(BuildUrl(query, options.Value.ApiKey), cancellationToken);
            response.EnsureSuccessStatusCode();
            body = await response.Content.ReadFromJsonAsync<SearchResponse>(cancellationToken);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException
            || (e is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogError("Google Places request failed: {Reason}", e.GetType().Name);
            throw new RestaurantSearchException("Google Places could not be reached.", e);
        }

        // Google reports most errors in the body, with HTTP status 200.
        if (body?.Status is not ("OK" or "ZERO_RESULTS"))
        {
            logger.LogError("Google Places returned status {Status}", body?.Status);
            throw new RestaurantSearchException("Google Places rejected the request.");
        }

        return body.Results.Select(ToRestaurant).OfType<Restaurant>().ToList();
    }

    private static string BuildUrl(RestaurantQuery q, string key)
    {
        // Invariant culture: some locales would write 25,76 instead of 25.76.
        var url = string.Create(CultureInfo.InvariantCulture,
            $"maps/api/place/nearbysearch/json?location={q.Latitude},{q.Longitude}&radius={q.Radius}&type=restaurant");
        if (q.MinPrice is not null) url += $"&minprice={q.MinPrice}";
        if (q.MaxPrice is not null) url += $"&maxprice={q.MaxPrice}";
        return $"{url}&key={Uri.EscapeDataString(key)}";
    }

    private static Restaurant? ToRestaurant(Place place)
    {
        if (place is not { PlaceId: { Length: > 0 } id, Name: { Length: > 0 } name, Geometry.Location: { } location })
        {
            return null;
        }
        return new Restaurant(
            id, name, location.Lat, location.Lng, place.Rating, place.PriceLevel,
            place.PriceLevel switch
            {
                0 => "Free",
                1 => "Inexpensive",
                2 => "Moderate",
                3 => "Expensive",
                4 => "Very expensive",
                _ => "Unknown",
            },
            place.Photos?.FirstOrDefault()?.PhotoReference,
            $"https://www.google.com/maps/place/?q=place_id:{Uri.EscapeDataString(id)}");
    }

    private record SearchResponse(
        [property: JsonPropertyName("status")] string? Status,
        [property: JsonPropertyName("results")] List<Place>? ResultsOrNull)
    {
        [JsonIgnore]
        public List<Place> Results => ResultsOrNull ?? [];
    }

    private record Place(
        [property: JsonPropertyName("place_id")] string? PlaceId,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("geometry")] Geometry? Geometry,
        [property: JsonPropertyName("rating")] double? Rating,
        [property: JsonPropertyName("price_level")] int? PriceLevel,
        [property: JsonPropertyName("photos")] List<Photo>? Photos);

    private record Geometry([property: JsonPropertyName("location")] Location? Location);

    private record Location(
        [property: JsonPropertyName("lat")] double Lat,
        [property: JsonPropertyName("lng")] double Lng);

    private record Photo([property: JsonPropertyName("photo_reference")] string? PhotoReference);
}
