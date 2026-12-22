using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RestaurantFinder.Api.Models;
using RestaurantFinder.Api.Services;
using Xunit;

namespace RestaurantFinder.Tests;

/// <summary>Runs the whole app against a fake Google, so no key or network is needed.</summary>
public class RestaurantsApiTests
{
    private const string OneGoodOneBroken = """
        {"status":"OK","results":[
          {"place_id":"abc","name":"Cafe","geometry":{"location":{"lat":25.7,"lng":-80.1}},
           "rating":4.5,"price_level":2,"photos":[{"photo_reference":"p1"}]},
          {"place_id":"no-name"}]}
        """;

    [Fact]
    public async Task ReturnsRestaurantsAndSkipsIncompleteOnes()
    {
        var google = new FakeGoogle(OneGoodOneBroken);
        var found = await Client(google).GetFromJsonAsync<List<Restaurant>>("/api/restaurants?minPrice=1&maxPrice=3");

        var cafe = Assert.Single(found!);
        Assert.Equal("Cafe", cafe.Name);
        Assert.Equal("Moderate", cafe.PriceLabel);
        Assert.Equal("p1", cafe.PhotoReference);
        Assert.Contains("location=25.7617,-80.1918", google.LastUrl);
        Assert.Contains("minprice=1&maxprice=3", google.LastUrl);
    }

    [Fact]
    public async Task NoResultsIsAnEmptyList()
    {
        var found = await Client(new FakeGoogle("""{"status":"ZERO_RESULTS","results":[]}"""))
            .GetFromJsonAsync<List<Restaurant>>("/api/restaurants");
        Assert.Empty(found!);
    }

    [Theory]
    [InlineData("latitude=91")]
    [InlineData("radius=0")]
    [InlineData("minPrice=4&maxPrice=1")]
    public async Task RejectsBadInputWithoutCallingGoogle(string query)
    {
        var google = new FakeGoogle(OneGoodOneBroken);
        var response = await Client(google).GetAsync("/api/restaurants?" + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(google.LastUrl);
    }

    [Theory]
    [InlineData("""{"status":"REQUEST_DENIED","results":[]}""", HttpStatusCode.OK)]
    [InlineData("oops", HttpStatusCode.OK)]
    [InlineData("{}", HttpStatusCode.InternalServerError)]
    public async Task GoogleFailuresBecomeBadGatewayAndNeverLeakTheKey(string body, HttpStatusCode status)
    {
        var response = await Client(new FakeGoogle(body, status)).GetAsync("/api/restaurants");
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.DoesNotContain("test-key", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task MissingKeyIsReported()
    {
        var google = new FakeGoogle(OneGoodOneBroken);
        var response = await Client(google, key: "").GetAsync("/api/restaurants");
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Contains("not configured", await response.Content.ReadAsStringAsync());
        Assert.Null(google.LastUrl);
    }

    private static HttpClient Client(FakeGoogle google, string key = "test-key") =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.ConfigureTestServices(services =>
            {
                services.PostConfigure<GooglePlacesOptions>(o => o.ApiKey = key);
                services.AddHttpClient<IRestaurantSearch, GooglePlacesClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => google);
            })).CreateClient();

    private class FakeGoogle(string body, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public string? LastUrl { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            LastUrl = request.RequestUri!.ToString();
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }
}
