using RestaurantFinder.Api.Models;

namespace RestaurantFinder.Api.Services;

public interface IRestaurantSearch
{
    Task<IReadOnlyList<Restaurant>> SearchAsync(RestaurantQuery query, CancellationToken cancellationToken);
}

/// <summary>The search provider could not answer. The message is safe to show to callers.</summary>
public class RestaurantSearchException(string message, Exception? inner = null) : Exception(message, inner);
