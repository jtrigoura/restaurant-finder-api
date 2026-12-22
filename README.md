# Restaurant finder API

An ASP.NET Core 8 web API that finds restaurants near a location with the Google Places API.

## Run it

Needs the [.NET 8 SDK](https://dotnet.microsoft.com/download) and a Google Places API key.

```bash
cd src/RestaurantFinder.Api
dotnet user-secrets set "GooglePlaces:ApiKey" "<your key>"
dotnet run
```

Then open <http://localhost:5080/swagger>. In production, set the `GooglePlaces__ApiKey` environment variable instead. The key never belongs in the repository.

## Use it

```http
GET /api/restaurants?latitude=25.7617&longitude=-80.1918&radius=2000&minPrice=1&maxPrice=3
```

| Parameter | Default | Allowed |
| --- | --- | --- |
| `latitude`, `longitude` | Brickell, Miami | A valid coordinate |
| `radius` | 5000 | 1 to 50000 metres |
| `minPrice`, `maxPrice` | none | 0 (free) to 4 (very expensive) |

```json
[
  {
    "placeId": "abc",
    "name": "Cafe",
    "latitude": 25.7,
    "longitude": -80.1,
    "rating": 4.5,
    "priceLevel": 2,
    "priceLabel": "Moderate",
    "photoReference": "p1",
    "googleMapsUrl": "https://www.google.com/maps/place/?q=place_id:abc"
  }
]
```

Bad input returns `400`. If Google cannot be reached or rejects the request, the API returns `502` with a plain message and never exposes the key. Google returns at most 20 places per request.

## Test it

```bash
dotnet test
```

The tests run the whole app against a fake Google, so they need no key and no network.
