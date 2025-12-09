using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.TypeConversion;
using System.Globalization;
using ConsoleApp1.Models;

namespace ConsoleApp1.Extract;

/// <summary>
/// Extracts gaming data from a CSV file (game.csv)
/// Implements IExtractor to read and parse CSV records into GamingDataRecord objects
/// </summary>
public class CsvExtractor : IExtractor<GamingDataRecord>
{
    private readonly string _filePath;
    
    /// <summary>
    /// Initializes a new instance of CsvExtractor
    /// </summary>
    /// <param name="filePath">Full path to the CSV file to extract from</param>
    public CsvExtractor(string filePath)
    {
        _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
    }
    
    /// <summary>
    /// Extracts all records from the CSV file
    /// Uses lazy evaluation with yield return for memory efficiency
    /// </summary>
    public IEnumerable<GamingDataRecord> Extract()
    {
        if (!ValidateSource())
        {
            throw new InvalidOperationException($"Source file is not valid: {_filePath}");
        }
        
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            TrimOptions = TrimOptions.Trim,
            MissingFieldFound = null // Ignore missing fields
        };
        
        using var reader = new StreamReader(_filePath);
        using var csv = new CsvReader(reader, config);
        
        // Register the class map for column name mapping
        csv.Context.RegisterClassMap<GamingDataRecordMap>();
        
        var records = csv.GetRecords<GamingDataRecord>();
        
        foreach (var record in records)
        {
            yield return record;
        }
    }
    
    /// <summary>
    /// Gets the total number of records in the CSV file (excluding header)
    /// </summary>
    public int GetRecordCount()
    {
        if (!ValidateSource())
        {
            return -1;
        }
        
        try
        {
            var lineCount = File.ReadAllLines(_filePath).Length;
            // Subtract 1 for the header row
            return lineCount > 0 ? lineCount - 1 : 0;
        }
        catch
        {
            return -1;
        }
    }
    
    /// <summary>
    /// Validates that the CSV file exists and is accessible
    /// </summary>
    public bool ValidateSource()
    {
        try
        {
            return File.Exists(_filePath) && new FileInfo(_filePath).Length > 0;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
/// Maps CSV column names (with underscores) to GamingDataRecord properties (PascalCase)
/// CsvHelper uses this to automatically map columns to properties
/// </summary>
public sealed class GamingDataRecordMap : ClassMap<GamingDataRecord>
{
    public GamingDataRecordMap()
    {
        Map(m => m.Year).Name("Year");
        Map(m => m.Country).Name("Country");
        Map(m => m.Region).Name("Region");
        Map(m => m.GamingRevenueBillionUSD).Name("Gaming_Revenue_BillionUSD");
        Map(m => m.EsportsRevenueMillionUSD).Name("Esports_Revenue_MillionUSD");
        Map(m => m.ActivePlayersMillion).Name("Active_Players_Million");
        Map(m => m.EsportsViewersMillion).Name("Esports_Viewers_Million");
        Map(m => m.AvgSpendingUSD).Name("Avg_Spending_USD");
        Map(m => m.TopGenre).Name("Top_Genre");
        Map(m => m.TopPlatform).Name("Top_Platform");
        Map(m => m.EsportsTournamentsCount).Name("Esports_Tournaments_Count");
        Map(m => m.ProPlayersCount).Name("Pro_Players_Count");
        Map(m => m.InternetPenetrationPercent).Name("Internet_Penetration_Percent");
        Map(m => m.AvgLatencyMs).Name("Avg_Latency_ms");
        Map(m => m.ARVRAdoptionIndex).Name("AR_VR_Adoption_Index");
        Map(m => m.StreamingInfluenceIndex).Name("Streaming_Influence_Index");
        Map(m => m.CovidImpactIndex).Name("Covid_Impact_Index");
        Map(m => m.FemaleGamerPercent).Name("Female_Gamer_Percent");
        Map(m => m.MobileGamingShare).Name("Mobile_Gaming_Share");
        Map(m => m.EsportsPrizePoolMillionUSD).Name("Esports_PrizePool_MillionUSD");
        Map(m => m.GamingCompaniesCount).Name("Gaming_Companies_Count");
        
        // Ignore metadata fields - they're set during transformation, not from CSV
        Map(m => m.IsValid).Ignore();
        Map(m => m.ValidationErrors).Ignore();
        Map(m => m.ProcessedAt).Ignore();
    }
}

