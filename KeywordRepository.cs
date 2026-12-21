using Microsoft.Data.Sqlite;

namespace BrowserSimplu;

public sealed class KeywordRepository
{
    // Singleton cu Lazy<T>: instanta se creeaza o singura data, la prima folosire
    private static readonly Lazy<KeywordRepository> _instance =
        new(() => new KeywordRepository("Data Source=blocked.db"));

    public static KeywordRepository Instance => _instance.Value;

    private readonly string _connectionString;

    private KeywordRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    // creeaza tabelele daca nu exista (se apeleaza la pornire)
    public async Task InitializeAsync()
    {
        using var con = new SqliteConnection(_connectionString);
        await con.OpenAsync();

        using var cmd = con.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Keywords (
                Id      INTEGER PRIMARY KEY AUTOINCREMENT,
                Keyword TEXT NOT NULL UNIQUE COLLATE NOCASE
            );";
        await cmd.ExecuteNonQueryAsync();

        // tabela pentru jurnalul paginilor blocate (bonus)
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS BlockedLog (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                BlockedAt TEXT NOT NULL,
                Url       TEXT NOT NULL,
                Keyword   TEXT NOT NULL
            );";
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<string>> GetAllAsync()
    {
        using var con = new SqliteConnection(_connectionString);
        await con.OpenAsync();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT Keyword FROM Keywords ORDER BY Keyword";

        using var reader = await cmd.ExecuteReaderAsync();
        var keywords = new List<string>();
        while (await reader.ReadAsync())
        {
            keywords.Add(reader.GetString(0));
        }
        return keywords;
    }

    // false daca exista deja cuvantul
    public async Task<bool> AddAsync(string keyword)
    {
        using var con = new SqliteConnection(_connectionString);
        await con.OpenAsync();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "INSERT INTO Keywords (Keyword) VALUES (@keyword)";
        cmd.Parameters.AddWithValue("@keyword", keyword);

        try
        {
            await cmd.ExecuteNonQueryAsync();
            return true;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)   // UNIQUE: duplicat
        {
            return false;
        }
    }

    public async Task<bool> DeleteAsync(string keyword)
    {
        using var con = new SqliteConnection(_connectionString);
        await con.OpenAsync();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "DELETE FROM Keywords WHERE Keyword = @keyword";
        cmd.Parameters.AddWithValue("@keyword", keyword);
        return await cmd.ExecuteNonQueryAsync() == 1;
    }

    public async Task AddLogAsync(string url, string keyword)
    {
        using var con = new SqliteConnection(_connectionString);
        await con.OpenAsync();
        using var cmd = con.CreateCommand();
        cmd.CommandText = @"INSERT INTO BlockedLog (BlockedAt, Url, Keyword)
                            VALUES (@date, @url, @keyword)";
        cmd.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.Parameters.AddWithValue("@url", url);
        cmd.Parameters.AddWithValue("@keyword", keyword);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<string>> GetLogAsync()
    {
        using var con = new SqliteConnection(_connectionString);
        await con.OpenAsync();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT BlockedAt, Keyword, Url FROM BlockedLog ORDER BY Id DESC";

        using var reader = await cmd.ExecuteReaderAsync();
        var items = new List<string>();
        while (await reader.ReadAsync())
        {
            items.Add($"{reader.GetString(0)}  [{reader.GetString(1)}]  {reader.GetString(2)}");
        }
        return items;
    }
}
