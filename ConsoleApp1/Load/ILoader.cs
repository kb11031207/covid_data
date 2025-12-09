namespace ConsoleApp1.Load;

/// <summary>
/// Interface for loading data into a target system (database, file, API, etc.)
/// Supports async operations for better performance with I/O operations
/// </summary>
/// <typeparam name="T">The typeas of records to load (e.g., GamingDataRecord)</typeparam>
public interface ILoader<T>
{
    /// <summary>
    /// Loads a collection of records into the target system
    /// </summary>
    /// <param name="records">The records to load</param>
    /// <returns>The number of records successfully loaded</returns>
    Task<int> LoadAsync(IEnumerable<T> records);
    
    /// <summary>
    /// Tests the connection to the target system
    /// Useful for early validation before attempting to load data
    /// </summary>
    /// <returns>True if connection is successful, false otherwise</returns>
    Task<bool> TestConnectionAsync();
    
    /// <summary>
    /// Creates the target table/schema if it doesn't already exist
    /// Ensures the target is ready to receive data
    /// </summary>
    /// <returns>Task representing the async operation</returns>
    Task CreateTableIfNotExistsAsync();
}

