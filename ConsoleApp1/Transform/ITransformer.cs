namespace ConsoleApp1.Transform;

/// <summary>
/// Interface for transforming and cleaning data
/// Takes input records, validates them, and returns cleaned/transformed records
/// </summary>
/// <typeparam name="TInput">The input type (typically the raw data model)</typeparam>
/// <typeparam name="TOutput">The output type (typically the cleaned/transformed data model)</typeparam>
public interface ITransformer<TInput, TOutput>
{
    /// <summary>
    /// Transforms a single input record to an output record
    /// </summary>
    /// <param name="input">The input record to transform</param>
    /// <returns>The transformed output record</returns>
    TOutput Transform(TInput input);
    
    /// <summary>
    /// Validates a single input record according to business rules
    /// </summary>
    /// <param name="input">The input record to validate</param>
    /// <returns>Validation result indicating success/failure and any errors</returns>
    ValidationResult Validate(TInput input);
    
    /// <summary>
    /// Transforms a batch of input records to output records
    /// Allows for batch-level optimizations and validation
    /// </summary>
    /// <param name="inputs">The collection of input records to transform</param>
    /// <returns>Enumerable collection of transformed output records</returns>
    IEnumerable<TOutput> TransformBatch(IEnumerable<TInput> inputs);
}

