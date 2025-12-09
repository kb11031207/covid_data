using ConsoleApp1.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Text;

namespace ConsoleApp1.Load;

/// <summary>
/// Loads gaming data into SQL Server using a star schema (fact and dimension tables)
/// Implements dimension lookups and fact table inserts with foreign key relationships
/// </summary>
public class SqlServerLoader : ILoader<GamingDataRecord>
{
    private readonly string _connectionString;
    private readonly Dictionary<int, int> _yearCache = new();
    private readonly Dictionary<(string Country, string Region), int> _countryCache = new();
    private readonly Dictionary<string, int> _genreCache = new();
    private readonly Dictionary<string, int> _platformCache = new();
    
    /// <summary>
    /// Initializes a new instance of SqlServerLoader
    /// </summary>
    /// <param name="connectionString">SQL Server connection string</param>
    public SqlServerLoader(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }
    
    /// <summary>
    /// Tests the connection to SQL Server
    /// </summary>
    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            return connection.State == ConnectionState.Open;
        }
        catch
        {
            return false;
        }
    }
    
    /// <summary>
    /// Creates all database tables and schema if they don't exist
    /// Reads and executes the DatabaseSchema.sql file
    /// </summary>
    public async Task CreateTableIfNotExistsAsync()
    {
        var schemaPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Load", "DatabaseSchema.sql");
        
        // Try alternative paths if file not found
        if (!File.Exists(schemaPath))
        {
            var currentDir = Directory.GetCurrentDirectory();
            schemaPath = Path.Combine(currentDir, "Load", "DatabaseSchema.sql");
        }
        
        if (!File.Exists(schemaPath))
        {
            throw new FileNotFoundException($"Schema file not found at: {schemaPath}");
        }
        
        var schemaScript = await File.ReadAllTextAsync(schemaPath);
        
        // Split by GO statements and execute each batch
        var batches = schemaScript.Split(new[] { "GO", "go", "Go" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(b => b.Trim())
            .Where(b => !string.IsNullOrWhiteSpace(b));
        
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        
        foreach (var batch in batches)
        {
            if (string.IsNullOrWhiteSpace(batch))
                continue;
                
            await using var command = new SqlCommand(batch, connection);
            try
            {
                await command.ExecuteNonQueryAsync();
            }
            catch (SqlException ex) when (ex.Number == 2714 || ex.Number == 2715) // Object already exists
            {
                // Ignore "object already exists" errors
                continue;
            }
        }
        
        // Clear caches after schema creation
        ClearCaches();
    }
    
    /// <summary>
    /// Loads gaming data records into the database using star schema
    /// Handles dimension lookups and fact table inserts
    /// </summary>
    public async Task<int> LoadAsync(IEnumerable<GamingDataRecord> records)
    {
        var recordsList = records.Where(r => r != null && r.IsValid).ToList();
        
        if (!recordsList.Any())
        {
            return 0;
        }
        
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        
        // Ensure dimensions are populated
        await EnsureDimensionsAsync(connection, recordsList);
        
        // Create DataTable for bulk insert
        var factTable = CreateFactDataTable();
        
        // Populate DataTable with records
        foreach (var record in recordsList)
        {
            var yearId = await GetOrCreateYearIdAsync(connection, record.Year);
            var countryId = await GetOrCreateCountryIdAsync(connection, record.Country, record.Region);
            var genreId = await GetOrCreateGenreIdAsync(connection, record.TopGenre);
            var platformId = await GetOrCreatePlatformIdAsync(connection, record.TopPlatform);
            
            var row = factTable.NewRow();
            row["YearId"] = yearId;
            row["CountryId"] = countryId;
            row["GenreId"] = genreId;
            row["PlatformId"] = platformId;
            row["GamingRevenueBillionUSD"] = (decimal)record.GamingRevenueBillionUSD;
            row["EsportsRevenueMillionUSD"] = (decimal)record.EsportsRevenueMillionUSD;
            row["ActivePlayersMillion"] = (decimal)record.ActivePlayersMillion;
            row["EsportsViewersMillion"] = (decimal)record.EsportsViewersMillion;
            row["AvgSpendingUSD"] = (decimal)record.AvgSpendingUSD;
            row["EsportsTournamentsCount"] = record.EsportsTournamentsCount;
            row["ProPlayersCount"] = record.ProPlayersCount;
            row["InternetPenetrationPercent"] = (decimal)record.InternetPenetrationPercent;
            row["AvgLatencyMs"] = (decimal)record.AvgLatencyMs;
            row["ARVRAdoptionIndex"] = (decimal)record.ARVRAdoptionIndex;
            row["StreamingInfluenceIndex"] = (decimal)record.StreamingInfluenceIndex;
            row["CovidImpactIndex"] = (decimal)record.CovidImpactIndex;
            row["FemaleGamerPercent"] = (decimal)record.FemaleGamerPercent;
            row["MobileGamingShare"] = (decimal)record.MobileGamingShare;
            row["EsportsPrizePoolMillionUSD"] = (decimal)record.EsportsPrizePoolMillionUSD;
            row["GamingCompaniesCount"] = record.GamingCompaniesCount;
            row["ProcessedAt"] = record.ProcessedAt;
            
            factTable.Rows.Add(row);
        }
        
        // Bulk insert using SqlBulkCopy
        using var bulkCopy = new SqlBulkCopy(connection)
        {
            DestinationTableName = "FactGamingData",
            BatchSize = 1000
        };
        
        // Map columns
        foreach (DataColumn column in factTable.Columns)
        {
            bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
        }
        
        await bulkCopy.WriteToServerAsync(factTable);
        
        return recordsList.Count;
    }
    
    /// <summary>
    /// Ensures all dimension values exist in the database
    /// </summary>
    private async Task EnsureDimensionsAsync(SqlConnection connection, List<GamingDataRecord> records)
    {
        var years = records.Select(r => r.Year).Distinct().ToList();
        var countries = records.Select(r => (r.Country, r.Region)).Distinct().ToList();
        var genres = records.Select(r => r.TopGenre).Distinct().ToList();
        var platforms = records.Select(r => r.TopPlatform).Distinct().ToList();
        
        // Pre-populate dimension caches
        foreach (var year in years)
        {
            await GetOrCreateYearIdAsync(connection, year);
        }
        
        foreach (var (country, region) in countries)
        {
            await GetOrCreateCountryIdAsync(connection, country, region);
        }
        
        foreach (var genre in genres)
        {
            await GetOrCreateGenreIdAsync(connection, genre);
        }
        
        foreach (var platform in platforms)
        {
            await GetOrCreatePlatformIdAsync(connection, platform);
        }
    }
    
    private async Task<int> GetOrCreateYearIdAsync(SqlConnection connection, int year)
    {
        if (_yearCache.TryGetValue(year, out var yearId))
        {
            return yearId;
        }
        
        // Try to get existing
        await using var selectCmd = new SqlCommand(
            "SELECT YearId FROM DimYear WHERE Year = @Year",
            connection);
        selectCmd.Parameters.AddWithValue("@Year", year);
        
        var existingId = await selectCmd.ExecuteScalarAsync();
        if (existingId != null && existingId != DBNull.Value)
        {
            yearId = Convert.ToInt32(existingId);
            _yearCache[year] = yearId;
            return yearId;
        }
        
        // Insert new
        await using var insertCmd = new SqlCommand(
            "INSERT INTO DimYear (Year) OUTPUT INSERTED.YearId VALUES (@Year)",
            connection);
        insertCmd.Parameters.AddWithValue("@Year", year);
        
        yearId = Convert.ToInt32(await insertCmd.ExecuteScalarAsync());
        _yearCache[year] = yearId;
        return yearId;
    }
    
    private async Task<int> GetOrCreateCountryIdAsync(SqlConnection connection, string country, string region)
    {
        var key = (country, region);
        if (_countryCache.TryGetValue(key, out var countryId))
        {
            return countryId;
        }
        
        // Try to get existing
        await using var selectCmd = new SqlCommand(
            "SELECT CountryId FROM DimCountry WHERE Country = @Country AND Region = @Region",
            connection);
        selectCmd.Parameters.AddWithValue("@Country", country);
        selectCmd.Parameters.AddWithValue("@Region", region);
        
        var existingId = await selectCmd.ExecuteScalarAsync();
        if (existingId != null && existingId != DBNull.Value)
        {
            countryId = Convert.ToInt32(existingId);
            _countryCache[key] = countryId;
            return countryId;
        }
        
        // Insert new
        await using var insertCmd = new SqlCommand(
            "INSERT INTO DimCountry (Country, Region) OUTPUT INSERTED.CountryId VALUES (@Country, @Region)",
            connection);
        insertCmd.Parameters.AddWithValue("@Country", country);
        insertCmd.Parameters.AddWithValue("@Region", region);
        
        countryId = Convert.ToInt32(await insertCmd.ExecuteScalarAsync());
        _countryCache[key] = countryId;
        return countryId;
    }
    
    private async Task<int> GetOrCreateGenreIdAsync(SqlConnection connection, string genre)
    {
        if (_genreCache.TryGetValue(genre, out var genreId))
        {
            return genreId;
        }
        
        // Try to get existing
        await using var selectCmd = new SqlCommand(
            "SELECT GenreId FROM DimGenre WHERE Genre = @Genre",
            connection);
        selectCmd.Parameters.AddWithValue("@Genre", genre);
        
        var existingId = await selectCmd.ExecuteScalarAsync();
        if (existingId != null && existingId != DBNull.Value)
        {
            genreId = Convert.ToInt32(existingId);
            _genreCache[genre] = genreId;
            return genreId;
        }
        
        // Insert new
        await using var insertCmd = new SqlCommand(
            "INSERT INTO DimGenre (Genre) OUTPUT INSERTED.GenreId VALUES (@Genre)",
            connection);
        insertCmd.Parameters.AddWithValue("@Genre", genre);
        
        genreId = Convert.ToInt32(await insertCmd.ExecuteScalarAsync());
        _genreCache[genre] = genreId;
        return genreId;
    }
    
    private async Task<int> GetOrCreatePlatformIdAsync(SqlConnection connection, string platform)
    {
        if (_platformCache.TryGetValue(platform, out var platformId))
        {
            return platformId;
        }
        
        // Try to get existing
        await using var selectCmd = new SqlCommand(
            "SELECT PlatformId FROM DimPlatform WHERE Platform = @Platform",
            connection);
        selectCmd.Parameters.AddWithValue("@Platform", platform);
        
        var existingId = await selectCmd.ExecuteScalarAsync();
        if (existingId != null && existingId != DBNull.Value)
        {
            platformId = Convert.ToInt32(existingId);
            _platformCache[platform] = platformId;
            return platformId;
        }
        
        // Insert new
        await using var insertCmd = new SqlCommand(
            "INSERT INTO DimPlatform (Platform) OUTPUT INSERTED.PlatformId VALUES (@Platform)",
            connection);
        insertCmd.Parameters.AddWithValue("@Platform", platform);
        
        platformId = Convert.ToInt32(await insertCmd.ExecuteScalarAsync());
        _platformCache[platform] = platformId;
        return platformId;
    }
    
    private static DataTable CreateFactDataTable()
    {
        var table = new DataTable();
        
        table.Columns.Add("YearId", typeof(int));
        table.Columns.Add("CountryId", typeof(int));
        table.Columns.Add("GenreId", typeof(int));
        table.Columns.Add("PlatformId", typeof(int));
        table.Columns.Add("GamingRevenueBillionUSD", typeof(decimal));
        table.Columns.Add("EsportsRevenueMillionUSD", typeof(decimal));
        table.Columns.Add("ActivePlayersMillion", typeof(decimal));
        table.Columns.Add("EsportsViewersMillion", typeof(decimal));
        table.Columns.Add("AvgSpendingUSD", typeof(decimal));
        table.Columns.Add("EsportsTournamentsCount", typeof(int));
        table.Columns.Add("ProPlayersCount", typeof(int));
        table.Columns.Add("InternetPenetrationPercent", typeof(decimal));
        table.Columns.Add("AvgLatencyMs", typeof(decimal));
        table.Columns.Add("ARVRAdoptionIndex", typeof(decimal));
        table.Columns.Add("StreamingInfluenceIndex", typeof(decimal));
        table.Columns.Add("CovidImpactIndex", typeof(decimal));
        table.Columns.Add("FemaleGamerPercent", typeof(decimal));
        table.Columns.Add("MobileGamingShare", typeof(decimal));
        table.Columns.Add("EsportsPrizePoolMillionUSD", typeof(decimal));
        table.Columns.Add("GamingCompaniesCount", typeof(int));
        table.Columns.Add("ProcessedAt", typeof(DateTime));
        
        return table;
    }
    
    private void ClearCaches()
    {
        _yearCache.Clear();
        _countryCache.Clear();
        _genreCache.Clear();
        _platformCache.Clear();
    }
}

