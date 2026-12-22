using Microsoft.AspNetCore.Mvc;
using RestaurantFinder.Api.Models;
using RestaurantFinder.Api.Services;

namespace RestaurantFinder.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
public class RestaurantsController(IRestaurantSearch search) : ControllerBase
{
    /// <summary>Finds restaurants near a location.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<Restaurant>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<IReadOnlyList<Restaurant>>> Get(
        [FromQuery] RestaurantQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await search.SearchAsync(query, cancellationToken));
        }
        catch (RestaurantSearchException e)
        {
            return Problem(e.Message, statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
