using ConsoleApp1.Extract;
using ConsoleApp1.Transform;
using ConsoleApp1.Load;
using ConsoleApp1.Models;
using System.Diagnostics;

// ============================================
// Complete ETL Pipeline - Extract, Transform, Load
// ============================================

Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
Console.WriteLine("║         Gaming Data ETL Pipeline - Star Schema            ║");
Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
Console.WriteLine();

// ============================================
// STEP 1: Configuration
// ============================================

// Find CSV file
string? csvPath = null;
var currentDir = new DirectoryInfo(Directory.GetCurrentDirectory());
var searchDir = currentDir;

for (int i = 0; i < 5 && searchDir != null; i++)
{
    var testPath = Path.Combine(searchDir.FullName, "game.csv");
    if (File.Exists(testPath))
    {
        csvPath = testPath;
        break;
    }
    searchDir = searchDir.Parent;
}

if (csvPath == null)
{
    Console.WriteLine("❌ ERROR: Could not find game.csv in the project directory structure");
    Console.WriteLine($"   Searched from: {currentDir.FullName}");
    return;
}

Console.WriteLine("📁 Configuration:");
Console.WriteLine($"   CSV File: {csvPath}");
Console.WriteLine();

// Database connection string
Console.WriteLine("🗄️  Database Connection:");
Console.WriteLine("   Enter connection string (or press Enter for default):");
Console.WriteLine("   Default: Server=localhost;Database=GamingDataWarehouse;Integrated Security=True;TrustServerCertificate=True;");
Console.Write("   > ");

var connectionString = Console.ReadLine()?.Trim();
if (string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = "Server=localhost;Database=GamingDataWarehouse;Integrated Security=True;TrustServerCertificate=True;";
    Console.WriteLine($"   Using default: {connectionString}");
}

Console.WriteLine();
Console.WriteLine("⚙️  Pipeline Options:");
Console.WriteLine("   Enter 'test' to test connection only (dry run)");
Console.WriteLine("   Enter 'full' or press Enter to run full ETL pipeline");
Console.Write("   > ");

var mode = Console.ReadLine()?.Trim().ToLower() ?? "full";
var isTestMode = mode == "test";

Console.WriteLine();
Console.WriteLine("════════════════════════════════════════════════════════════");
Console.WriteLine();

var stopwatch = Stopwatch.StartNew();

try
{
    // ============================================
    // STEP 2: EXTRACT - Read data from CSV
    // ============================================
    
    Console.WriteLine("📥 STEP 1: EXTRACT");
    Console.WriteLine("────────────────────────────────────────────────────────");
    
    var extractor = new CsvExtractor(csvPath);
    
    if (!extractor.ValidateSource())
    {
        Console.WriteLine("❌ ERROR: Source CSV file is not valid!");
        return;
    }
    
    var totalRecords = extractor.GetRecordCount();
    Console.WriteLine($"✓ CSV file validated");
    Console.WriteLine($"✓ Found {totalRecords:N0} records to process");
    Console.WriteLine();
    
    Console.WriteLine("   Extracting records...");
    var extractedRecords = extractor.Extract().ToList();
    Console.WriteLine($"✓ Extracted {extractedRecords.Count:N0} records");
    Console.WriteLine();
    
    // ============================================
    // STEP 3: TRANSFORM - Clean and validate data
    // ============================================
    
    Console.WriteLine("🔄 STEP 2: TRANSFORM");
    Console.WriteLine("────────────────────────────────────────────────────────");
    
    var cleaner = new DataCleaner();
    Console.WriteLine("   Cleaning and validating records...");
    
    var transformedRecords = cleaner.TransformBatch(extractedRecords).ToList();
    var validRecords = transformedRecords.Count(r => r.IsValid);
    var invalidRecords = transformedRecords.Count - validRecords;
    
    Console.WriteLine($"✓ Transformation complete");
    Console.WriteLine($"   Valid records: {validRecords:N0}");
    Console.WriteLine($"   Invalid records: {invalidRecords:N0}");
    
    if (invalidRecords > 0)
    {
        Console.WriteLine($"⚠️  Warning: {invalidRecords} records failed validation and will be skipped");
        var sampleInvalid = transformedRecords.Where(r => !r.IsValid).Take(3).ToList();
        foreach (var invalid in sampleInvalid)
        {
            Console.WriteLine($"   - {invalid.Year} - {invalid.Country}: {string.Join(", ", invalid.ValidationErrors.Take(2))}");
        }
    }
    Console.WriteLine();
    
    if (isTestMode)
    {
        Console.WriteLine("════════════════════════════════════════════════════════════");
        Console.WriteLine("🧪 TEST MODE: Skipping database load");
        Console.WriteLine($"✓ ETL Pipeline Test Complete!");
        Console.WriteLine($"   Processed {validRecords:N0} valid records in {stopwatch.Elapsed.TotalSeconds:F2} seconds");
        return;
    }
    
    // ============================================
    // STEP 4: LOAD - Write to SQL Server
    // ============================================
    
    Console.WriteLine("📤 STEP 3: LOAD");
    Console.WriteLine("────────────────────────────────────────────────────────");
    
    var loader = new SqlServerLoader(connectionString);
    
    // Test connection
    Console.WriteLine("   Testing database connection...");
    var canConnect = await loader.TestConnectionAsync();
    
    if (!canConnect)
    {
        Console.WriteLine("❌ ERROR: Cannot connect to database!");
        Console.WriteLine($"   Connection string: {connectionString}");
        Console.WriteLine();
        Console.WriteLine("   Please check:");
        Console.WriteLine("   1. SQL Server is running");
        Console.WriteLine("   2. Database exists (or create it: CREATE DATABASE GamingDataWarehouse;)");
        Console.WriteLine("   3. Connection string is correct");
        return;
    }
    
    Console.WriteLine("✓ Database connection successful");
    Console.WriteLine();
    
    // Create schema
    Console.WriteLine("   Creating database schema (if needed)...");
    try
    {
        await loader.CreateTableIfNotExistsAsync();
        Console.WriteLine("✓ Database schema ready");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️  Warning: Schema creation had issues: {ex.Message}");
        Console.WriteLine("   Continuing anyway...");
    }
    Console.WriteLine();
    
    // Load data
    Console.WriteLine($"   Loading {validRecords:N0} records into database...");
    Console.WriteLine("   (This may take a moment...)");
    
    var recordsToLoad = transformedRecords.Where(r => r.IsValid).ToList();
    var loadedCount = await loader.LoadAsync(recordsToLoad);
    
    Console.WriteLine($"✓ Load complete!");
    Console.WriteLine($"   Successfully loaded {loadedCount:N0} records");
    Console.WriteLine();
    
    // ============================================
    // SUMMARY
    // ============================================
    
    stopwatch.Stop();
    
    Console.WriteLine("════════════════════════════════════════════════════════════");
    Console.WriteLine("✅ ETL PIPELINE COMPLETE!");
    Console.WriteLine("════════════════════════════════════════════════════════════");
    Console.WriteLine();
    Console.WriteLine("📊 Summary:");
    Console.WriteLine($"   Total records in CSV: {totalRecords:N0}");
    Console.WriteLine($"   Valid records: {validRecords:N0}");
    Console.WriteLine($"   Invalid records: {invalidRecords:N0}");
    Console.WriteLine($"   Records loaded: {loadedCount:N0}");
    Console.WriteLine($"   Processing time: {stopwatch.Elapsed.TotalSeconds:F2} seconds");
    Console.WriteLine();
    Console.WriteLine("🗄️  Database Tables Created:");
    Console.WriteLine("   • DimYear (Year dimension)");
    Console.WriteLine("   • DimCountry (Country/Region dimension)");
    Console.WriteLine("   • DimGenre (Genre dimension)");
    Console.WriteLine("   • DimPlatform (Platform dimension)");
    Console.WriteLine("   • FactGamingData (Fact table with all metrics)");
    Console.WriteLine("   • vw_GamingData (Denormalized view)");
    Console.WriteLine();
    Console.WriteLine("💡 Query your data using:");
    Console.WriteLine("   SELECT * FROM vw_GamingData");
    Console.WriteLine();
}
catch (Exception ex)
{
    stopwatch.Stop();
    Console.WriteLine();
    Console.WriteLine("════════════════════════════════════════════════════════════");
    Console.WriteLine("❌ ERROR: Pipeline failed!");
    Console.WriteLine("════════════════════════════════════════════════════════════");
    Console.WriteLine($"Error: {ex.Message}");
    Console.WriteLine();
    Console.WriteLine($"Stack trace:");
    Console.WriteLine(ex.StackTrace);
}
