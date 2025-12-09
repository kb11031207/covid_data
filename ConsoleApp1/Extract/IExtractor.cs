namespace ConsoleApp1.Extract;

/// <summary>
/// Interface for extracting data from a source system
/// Supports multiple source types (CSV, JSON, Database, API, etc.)
/// </summary>
/// <typeparam name="T">The type of records to extract (e.g., GamingDataRecord)</typeparam>
public interface IExtractor<T>
{
    /// <summary>
    /// Extracts all records from the source
    /// Returns an IEnumerable for lazy evaluation and streaming support
    /// </summary>
    /// <returns>Enumerable collection of extracted records</returns>
    IEnumerable<T> Extract();
    
    /// <summary>
    /// Gets the total number of records available in the source
    /// Useful for progress tracking and validation
    /// </summary>
    /// <returns>Total record count, or -1 if count cannot be determined</returns>
    int GetRecordCount();
    
    /// <summary>
    /// Validates that the source is available and accessible
    /// </summary>
    /// <returns>True if source is valid and accessible, false otherwise</returns>
    bool ValidateSource();
}

