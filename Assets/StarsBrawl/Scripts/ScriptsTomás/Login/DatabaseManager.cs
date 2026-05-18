using UnityEngine;
using MySqlConnector;
using System.Collections.Generic;
using System.Threading.Tasks;

public class DatabaseManager : MonoBehaviour
{
    public static DatabaseManager Instance { get; private set; }

    private const string ConnectionString =
        "Server=localhost;" +
        "Database=brawl_stars;" +
        "User ID=root;" +
        "Password=root;" +      // ← pon tu contraseña si tienes
        "Port=3306;";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public async Task<List<Dictionary<string, object>>> QueryAsync(string sql)
    {
        var results = new List<Dictionary<string, object>>();

        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object>();
            for (int i = 0; i < reader.FieldCount; i++)
                row[reader.GetName(i)] = reader.GetValue(i);
            results.Add(row);
        }

        return results;
    }
}