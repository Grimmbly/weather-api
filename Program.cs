using FirstApi.Models;
using FirstApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddHttpClient();
builder.Services.AddSingleton(new CityDatabase("weather.db"));

var app = builder.Build();
app.UseCors();

// Simple shared secret
const string API_KEY = "jake-secret-123";

var cities = new Dictionary<string, (double lat, double lon)>(StringComparer.OrdinalIgnoreCase)
{
    ["Chicago"] = (41.85, -87.65),
    ["New York"] = (40.71, -74.01),
    ["Denver"] = (39.74, -104.99),
    ["Seattle"] = (47.61, -122.33),
    ["Miami"] = (25.76, -80.19),
    ["Champaign"] = (40.12, -88.24)
};

bool IsAuthorized(HttpRequest request)
{
    if (!request.Headers.TryGetValue("X-Api-Key", out var key))
        return false;

    return key == API_KEY;
}

// Root health check
app.MapGet("/", () => Results.Ok(new
{
    status = "API is running",
    endpoints = new[] { "/weather/{city}", "/saved-cities" }
}));

// Weather endpoint (public)
app.MapGet("/weather/{city}", async (string city, IHttpClientFactory httpClientFactory) =>
{
    double lat;
    double lon;

    if (cities.TryGetValue(city, out var coords))
    {
        lat = coords.lat;
        lon = coords.lon;
    }
    else
    {
        var geoClient = httpClientFactory.CreateClient();
        var geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(city)}&count=1";
        var geoRes = await geoClient.GetAsync(geoUrl);

        if (!geoRes.IsSuccessStatusCode)
            return Results.BadRequest(new { error = "Could not look up city" });

        var geoJson = await geoRes.Content.ReadFromJsonAsync<GeoResult>();
        if (geoJson?.results == null || geoJson.results.Length == 0)
            return Results.NotFound(new { error = $"City not found: {city}" });

        lat = geoJson.results[0].latitude;
        lon = geoJson.results[0].longitude;
        city = geoJson.results[0].name;
    }

    var client = httpClientFactory.CreateClient();
    var weatherUrl =
        $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
        $"&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m,precipitation" +
        $"&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_sum" +
        $"&temperature_unit=fahrenheit&wind_speed_unit=mph&timezone=auto";

    var weatherRes = await client.GetAsync(weatherUrl);
    if (!weatherRes.IsSuccessStatusCode)
        return Results.Problem("Failed to fetch weather");

    var weatherJson = await weatherRes.Content.ReadAsStringAsync();
    return Results.Content(weatherJson, "application/json");
});

// GET saved cities (public)
app.MapGet("/saved-cities", (CityDatabase db) =>
{
    return Results.Ok(db.GetAll());
});

// POST save a city (protected)
app.MapPost("/saved-cities", (SaveCityRequest request, CityDatabase db, HttpRequest http) =>
{
    if (!IsAuthorized(http))
        return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(request.Name))
        return Results.BadRequest(new { error = "Name is required" });

    if (request.Latitude < -90 || request.Latitude > 90)
        return Results.BadRequest(new { error = "Latitude must be between -90 and 90" });

    if (request.Longitude < -180 || request.Longitude > 180)
        return Results.BadRequest(new { error = "Longitude must be between -180 and 180" });

    var saved = db.Add(request);
    return Results.Ok(saved);
});

// DELETE a saved city (protected)
app.MapDelete("/saved-cities/{id}", (int id, CityDatabase db, HttpRequest http) =>
{
    if (!IsAuthorized(http))
        return Results.Unauthorized();

    var deleted = db.Delete(id);
    return deleted ? Results.Ok() : Results.NotFound(new { error = "City not found" });
});

var port = Environment.GetEnvironmentVariable("PORT") ?? "5199";
app.Run($"http://0.0.0.0:{port}");

record GeoResult(GeoItem[]? results);
record GeoItem(string name, double latitude, double longitude);