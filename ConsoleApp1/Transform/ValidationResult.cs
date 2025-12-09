namespace ConsoleApp1.Transform;

/// <summary>
/// Represents the result of validating a data record
/// Contains validation status and any error messages
/// </summary>
public class ValidationResult
{
    /// <summary>
    /// Indicates whether the record passed validation
    /// </summary>
    public bool IsValid { get; set; }
    
    /// <summary>
    /// List of validation error messages (empty if IsValid is true)
    /// </summary>
    public List<string> Errors { get; set; } = new();
    
    /// <summary>
    /// Creates a successful validation result
    /// </summary>
    public static ValidationResult Success() => new() { IsValid = true };
    
    /// <summary>
    /// Creates a failed validation result with error messages
    /// </summary>
    public static ValidationResult Failure(params string[] errors) => new()
    {
        IsValid = false,
        Errors = new List<string>(errors)
    };
}

