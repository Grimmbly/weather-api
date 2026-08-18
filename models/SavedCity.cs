namespace FirstApi.Models;

public class SavedCity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string SavedAt { get; set; } = "";
}

public class SaveCityRequest
{
    public string Name { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}