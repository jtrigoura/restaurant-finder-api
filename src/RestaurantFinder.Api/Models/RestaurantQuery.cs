using System.ComponentModel.DataAnnotations;

namespace RestaurantFinder.Api.Models;

/// <summary>Search options. The default location is Brickell, Miami.</summary>
public class RestaurantQuery : IValidatableObject
{
    [Range(-90, 90)]
    public double Latitude { get; init; } = 25.7617;

    [Range(-180, 180)]
    public double Longitude { get; init; } = -80.1918;

    /// <summary>Search radius in metres.</summary>
    [Range(1, 50000)]
    public int Radius { get; init; } = 5000;

    [Range(0, 4)]
    public int? MinPrice { get; init; }

    [Range(0, 4)]
    public int? MaxPrice { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (MinPrice > MaxPrice)
        {
            yield return new ValidationResult(
                "MinPrice must not be greater than MaxPrice.", [nameof(MinPrice), nameof(MaxPrice)]);
        }
    }
}
