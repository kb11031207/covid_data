namespace ConsoleApp1.Models;

/// <summary>
/// Represents a single record from the gaming data CSV file (game.csv)
/// Maps all 21 columns from the source data
/// </summary>
public class GamingDataRecord
{
    // Primary identifiers
    public int Year { get; set; }
    public string Country { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    
    // Financial metrics
    public double GamingRevenueBillionUSD { get; set; }
    public double EsportsRevenueMillionUSD { get; set; }
    
    // Player metrics
    public double ActivePlayersMillion { get; set; }
    public double EsportsViewersMillion { get; set; }
    public double AvgSpendingUSD { get; set; }
    
    // Categorical data
    public string TopGenre { get; set; } = string.Empty;
    public string TopPlatform { get; set; } = string.Empty;
    
    // Esports metrics
    public int EsportsTournamentsCount { get; set; }
    public int ProPlayersCount { get; set; }
    public double EsportsPrizePoolMillionUSD { get; set; }
    
    // Infrastructure metrics
    public double InternetPenetrationPercent { get; set; }
    public double AvgLatencyMs { get; set; }
    
    // Index metrics (0.0 to 1.0 typically)
    public double ARVRAdoptionIndex { get; set; }
    public double StreamingInfluenceIndex { get; set; }
    public double CovidImpactIndex { get; set; }
    
    // Demographics
    public double FemaleGamerPercent { get; set; }
    public double MobileGamingShare { get; set; }
    
    // Company metrics
    public int GamingCompaniesCount { get; set; }
    
    // Metadata for validation and processing tracking
    public bool IsValid { get; set; } = true;
    public List<string> ValidationErrors { get; set; } = new();
    public DateTime ProcessedAt { get; set; }
}

