# Database Setup Instructions

## Star Schema Design

This ETL pipeline uses a **star schema** data warehouse design with:

### Dimension Tables (lookup tables)
- **DimYear**: Year dimension
- **DimCountry**: Country and Region dimension
- **DimGenre**: Game genre dimension  
- **DimPlatform**: Gaming platform dimension

### Fact Table (measures/metrics)
- **FactGamingData**: Contains all gaming metrics with foreign keys to dimensions

### View
- **vw_GamingData**: Denormalized view for easy querying (joins all tables)

## Setup Steps

### 1. Create the Database

Run this in SQL Server Management Studio (SSMS) or Azure Data Studio:

```sql
CREATE DATABASE GamingDataWarehouse;
GO
```

### 2. Create the Schema

You have two options:

**Option A: Run the SQL Script Manually**
1. Open `DatabaseSchema.sql` in SSMS
2. Execute it against your `GamingDataWarehouse` database
3. Verify all tables and view are created

**Option B: Let the Loader Create It**
The `SqlServerLoader.CreateTableIfNotExistsAsync()` method will automatically create all tables when called.

### 3. Configure Connection String

Update your connection string format:

```
Server=localhost;Database=GamingDataWarehouse;Integrated Security=true;
```

Or with SQL Server authentication:

```
Server=localhost;Database=GamingDataWarehouse;User Id=youruser;Password=yourpassword;
```

Or for SQL Server Express:

```
Server=localhost\SQLEXPRESS;Database=GamingDataWarehouse;Integrated Security=true;
```

## How the Loader Works

1. **Dimension Management**: 
   - Automatically looks up or creates dimension records (Year, Country, Genre, Platform)
   - Uses caching for performance

2. **Fact Loading**:
   - Uses `SqlBulkCopy` for high-performance bulk inserts
   - Processes records in batches of 1000

3. **Schema Creation**:
   - Can automatically create all tables from `DatabaseSchema.sql`
   - Handles "already exists" errors gracefully

## Testing Without Database

If you want to test the loader without a database, it will gracefully fail on connection test, allowing you to verify the code structure.

