using Microsoft.Data.Sqlite;
using FirstApi.Models;

namespace FirstApi.Services;

public class CityDatabase
{
    private readonly string _dbPath;

    public CityDatabase(string dbPath)
    {
        _dbPath = dbPath;
        Initialize();
    }

    private void Initialize()
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS SavedCities (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Latitude REAL NOT NULL,
                Longitude REAL NOT NULL,
                SavedAt TEXT NOT NULL
            );";
        command.ExecuteNonQuery();
    }

    public List<SavedCity> GetAll()
    {
        var list = new List<SavedCity>();

        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, Latitude, Longitude, SavedAt FROM SavedCities ORDER BY SavedAt DESC";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new SavedCity
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Latitude = reader.GetDouble(2),
                Longitude = reader.GetDouble(3),
                SavedAt = reader.GetString(4)
            });
        }

        return list;
    }

    public SavedCity Add(SaveCityRequest request)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO SavedCities (Name, Latitude, Longitude, SavedAt)
            VALUES ($name, $lat, $lon, $savedAt);
            SELECT last_insert_rowid();";

        command.Parameters.AddWithValue("$name", request.Name.Trim());
        command.Parameters.AddWithValue("$lat", request.Latitude);
        command.Parameters.AddWithValue("$lon", request.Longitude);
        command.Parameters.AddWithValue("$savedAt", DateTime.UtcNow.ToString("o"));

        var newId = (long)(command.ExecuteScalar() ?? 0);

        return new SavedCity
        {
            Id = (int)newId,
            Name = request.Name.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            SavedAt = DateTime.UtcNow.ToString("o")
        };
    }

    public bool Delete(int id)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM SavedCities WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);

        return command.ExecuteNonQuery() > 0;
    }
}