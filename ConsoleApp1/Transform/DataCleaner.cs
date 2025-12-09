using ConsoleApp1.Models;
using System.Globalization;

namespace ConsoleApp1.Transform;

/// <summary>
/// Cleans and validates gaming data records using LINQ
/// Implements ITransformer to clean, validate, and transform GamingDataRecord objects
/// </summary>
public class DataCleaner : ITransformer<GamingDataRecord, GamingDataRecord>
{
    // Valid categorical values
    private static readonly HashSet<string> ValidGenres = new(StringComparer.OrdinalIgnoreCase)
    {
        "Strategy", "Sports", "MOBA", "RPG", "FPS"
    };
    
    private static readonly HashSet<string> ValidPlatforms = new(StringComparer.OrdinalIgnoreCase)
    {
        "Mobile", "Console", "PC"
    };
    
    private static readonly HashSet<string> ValidRegions = new(StringComparer.OrdinalIgnoreCase)
    {
        "North America", "Asia", "Europe", "South America", "Middle East", "Oceania", "Africa"
    };
    
    /// <summary>
    /// Transforms a single input record by cleaning and validating it
    /// </summary>
    public GamingDataRecord Transform(GamingDataRecord input)
    {
        if (input == null)
        {
            return new GamingDataRecord { IsValid = false, ValidationErrors = new List<string> { "Record is null" } };
        }
        
        // Create a copy to avoid modifying the original
        var cleaned = new GamingDataRecord
        {
            Year = input.Year,
            Country = CleanString(input.Country),
            Region = CleanString(input.Region),
            GamingRevenueBillionUSD = input.GamingRevenueBillionUSD,
            EsportsRevenueMillionUSD = input.EsportsRevenueMillionUSD,
            ActivePlayersMillion = input.ActivePlayersMillion,
            EsportsViewersMillion = input.EsportsViewersMillion,
            AvgSpendingUSD = input.AvgSpendingUSD,
            TopGenre = CleanString(input.TopGenre),
            TopPlatform = CleanString(input.TopPlatform),
            EsportsTournamentsCount = input.EsportsTournamentsCount,
            ProPlayersCount = input.ProPlayersCount,
            InternetPenetrationPercent = input.InternetPenetrationPercent,
            AvgLatencyMs = input.AvgLatencyMs,
            ARVRAdoptionIndex = input.ARVRAdoptionIndex,
            StreamingInfluenceIndex = input.StreamingInfluenceIndex,
            CovidImpactIndex = input.CovidImpactIndex,
            FemaleGamerPercent = input.FemaleGamerPercent,
            MobileGamingShare = input.MobileGamingShare,
            EsportsPrizePoolMillionUSD = input.EsportsPrizePoolMillionUSD,
            GamingCompaniesCount = input.GamingCompaniesCount,
            ProcessedAt = DateTime.UtcNow,
            ValidationErrors = new List<string>()
        };
        
        // Normalize categorical fields to Title Case
        cleaned.Country = ToTitleCase(cleaned.Country);
        cleaned.Region = ToTitleCase(cleaned.Region);
        cleaned.TopGenre = ToTitleCase(cleaned.TopGenre);
        cleaned.TopPlatform = ToTitleCase(cleaned.TopPlatform);
        
        // Validate the cleaned record
        var validationResult = Validate(cleaned);
        cleaned.IsValid = validationResult.IsValid;
        cleaned.ValidationErrors = validationResult.Errors;
        
        return cleaned;
    }
    
    /// <summary>
    /// Validates a single input record according to business rules
    /// </summary>
    public ValidationResult Validate(GamingDataRecord input)
    {
        var errors = new List<string>();
        
        if (input == null)
        {
            return ValidationResult.Failure("Record is null");
        }
        
        // Required field validations
        if (input.Year < 2000 || input.Year > 2030)
        {
            errors.Add($"Year {input.Year} is outside valid range (2000-2030)");
        }
        
        if (string.IsNullOrWhiteSpace(input.Country))
        {
            errors.Add("Country is required and cannot be empty");
        }
        
        if (string.IsNullOrWhiteSpace(input.Region))
        {
            errors.Add("Region is required and cannot be empty");
        }
        else if (!ValidRegions.Contains(input.Region))
        {
            errors.Add($"Invalid Region: '{input.Region}'. Must be one of: {string.Join(", ", ValidRegions)}");
        }
        
        if (string.IsNullOrWhiteSpace(input.TopGenre))
        {
            errors.Add("TopGenre is required and cannot be empty");
        }
        else if (!ValidGenres.Contains(input.TopGenre))
        {
            errors.Add($"Invalid TopGenre: '{input.TopGenre}'. Must be one of: {string.Join(", ", ValidGenres)}");
        }
        
        if (string.IsNullOrWhiteSpace(input.TopPlatform))
        {
            errors.Add("TopPlatform is required and cannot be empty");
        }
        else if (!ValidPlatforms.Contains(input.TopPlatform))
        {
            errors.Add($"Invalid TopPlatform: '{input.TopPlatform}'. Must be one of: {string.Join(", ", ValidPlatforms)}");
        }
        
        // Numeric range validations
        if (input.GamingRevenueBillionUSD < 0)
        {
            errors.Add($"GamingRevenueBillionUSD cannot be negative: {input.GamingRevenueBillionUSD}");
        }
        
        if (input.EsportsRevenueMillionUSD < 0)
        {
            errors.Add($"EsportsRevenueMillionUSD cannot be negative: {input.EsportsRevenueMillionUSD}");
        }
        
        if (input.ActivePlayersMillion < 0)
        {
            errors.Add($"ActivePlayersMillion cannot be negative: {input.ActivePlayersMillion}");
        }
        
        if (input.EsportsViewersMillion < 0)
        {
            errors.Add($"EsportsViewersMillion cannot be negative: {input.EsportsViewersMillion}");
        }
        
        if (input.AvgSpendingUSD < 0)
        {
            errors.Add($"AvgSpendingUSD cannot be negative: {input.AvgSpendingUSD}");
        }
        
        if (input.EsportsTournamentsCount < 0)
        {
            errors.Add($"EsportsTournamentsCount cannot be negative: {input.EsportsTournamentsCount}");
        }
        
        if (input.ProPlayersCount < 0)
        {
            errors.Add($"ProPlayersCount cannot be negative: {input.ProPlayersCount}");
        }
        
        if (input.InternetPenetrationPercent < 0 || input.InternetPenetrationPercent > 100)
        {
            errors.Add($"InternetPenetrationPercent must be between 0 and 100: {input.InternetPenetrationPercent}");
        }
        
        if (input.AvgLatencyMs <= 0 || input.AvgLatencyMs > 1000)
        {
            errors.Add($"AvgLatencyMs must be between 1 and 1000 ms: {input.AvgLatencyMs}");
        }
        
        // AR/VR Adoption Index: Allow negative values (can represent decline) from -0.1 to 1.0
        if (input.ARVRAdoptionIndex < -0.1 || input.ARVRAdoptionIndex > 1.0)
        {
            errors.Add($"ARVRAdoptionIndex must be between -0.1 and 1.0: {input.ARVRAdoptionIndex}");
        }
        
        // Streaming Influence Index: Can exceed 1.0 (growth multiplier), range 0.1 to 1.5
        if (input.StreamingInfluenceIndex < 0.1 || input.StreamingInfluenceIndex > 1.5)
        {
            errors.Add($"StreamingInfluenceIndex must be between 0.1 and 1.5: {input.StreamingInfluenceIndex}");
        }
        
        // COVID Impact Index: Standard 0-1 index
        if (input.CovidImpactIndex < 0 || input.CovidImpactIndex > 1.0)
        {
            errors.Add($"CovidImpactIndex must be between 0.0 and 1.0: {input.CovidImpactIndex}");
        }
        
        if (input.FemaleGamerPercent < 0 || input.FemaleGamerPercent > 100)
        {
            errors.Add($"FemaleGamerPercent must be between 0 and 100: {input.FemaleGamerPercent}");
        }
        
        if (input.MobileGamingShare < 0 || input.MobileGamingShare > 100)
        {
            errors.Add($"MobileGamingShare must be between 0 and 100: {input.MobileGamingShare}");
        }
        
        if (input.EsportsPrizePoolMillionUSD < 0)
        {
            errors.Add($"EsportsPrizePoolMillionUSD cannot be negative: {input.EsportsPrizePoolMillionUSD}");
        }
        
        if (input.GamingCompaniesCount < 0)
        {
            errors.Add($"GamingCompaniesCount cannot be negative: {input.GamingCompaniesCount}");
        }
        
        return errors.Count > 0 
            ? ValidationResult.Failure(errors.ToArray()) 
            : ValidationResult.Success();
    }
    
    /// <summary>
    /// Transforms a batch of input records using LINQ
    /// Filters out invalid records and returns only valid cleaned records
    /// </summary>
    public IEnumerable<GamingDataRecord> TransformBatch(IEnumerable<GamingDataRecord> inputs)
    {
        if (inputs == null)
        {
            return Enumerable.Empty<GamingDataRecord>();
        }
        
        return inputs
            .Where(r => r != null)  // Filter out null records
            .Select(Transform)       // Clean and validate each record
            .Where(r => r.IsValid);  // Keep only valid records
    }
    
    /// <summary>
    /// Cleans a string by trimming whitespace
    /// </summary>
    private static string CleanString(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }
    
    /// <summary>
    /// Converts a string to Title Case for consistency
    /// </summary>
    private static string ToTitleCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }
        
        var textInfo = CultureInfo.CurrentCulture.TextInfo;
        return textInfo.ToTitleCase(value.ToLower());
    }
}

