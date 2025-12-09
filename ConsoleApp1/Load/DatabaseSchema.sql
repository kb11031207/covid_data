-- Gaming Data Warehouse - Star Schema
-- Fact and Dimension Tables

-- Create Database (uncomment if needed)
-- CREATE DATABASE GamingDataWarehouse;
-- GO
-- USE GamingDataWarehouse;
-- GO

-- ============================================
-- DIMENSION TABLES
-- ============================================

-- DimYear: Year Dimension
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DimYear]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[DimYear] (
        [YearId] INT PRIMARY KEY IDENTITY(1,1),
        [Year] INT NOT NULL UNIQUE,
        [CreatedDate] DATETIME2 DEFAULT GETUTCDATE()
    );
    CREATE INDEX IX_DimYear_Year ON [dbo].[DimYear]([Year]);
END
GO

-- DimCountry: Country and Region Dimension
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DimCountry]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[DimCountry] (
        [CountryId] INT PRIMARY KEY IDENTITY(1,1),
        [Country] NVARCHAR(100) NOT NULL,
        [Region] NVARCHAR(100) NOT NULL,
        [CreatedDate] DATETIME2 DEFAULT GETUTCDATE(),
        UNIQUE ([Country], [Region])
    );
    CREATE INDEX IX_DimCountry_Country ON [dbo].[DimCountry]([Country]);
    CREATE INDEX IX_DimCountry_Region ON [dbo].[DimCountry]([Region]);
END
GO

-- DimGenre: Genre Dimension
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DimGenre]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[DimGenre] (
        [GenreId] INT PRIMARY KEY IDENTITY(1,1),
        [Genre] NVARCHAR(50) NOT NULL UNIQUE,
        [CreatedDate] DATETIME2 DEFAULT GETUTCDATE()
    );
    CREATE INDEX IX_DimGenre_Genre ON [dbo].[DimGenre]([Genre]);
END
GO

-- DimPlatform: Platform Dimension
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DimPlatform]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[DimPlatform] (
        [PlatformId] INT PRIMARY KEY IDENTITY(1,1),
        [Platform] NVARCHAR(50) NOT NULL UNIQUE,
        [CreatedDate] DATETIME2 DEFAULT GETUTCDATE()
    );
    CREATE INDEX IX_DimPlatform_Platform ON [dbo].[DimPlatform]([Platform]);
END
GO

-- ============================================
-- FACT TABLE
-- ============================================

-- FactGamingData: Main fact table with all metrics
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[FactGamingData]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[FactGamingData] (
        -- Primary Key
        [FactId] BIGINT PRIMARY KEY IDENTITY(1,1),
        
        -- Foreign Keys (Dimension References)
        [YearId] INT NOT NULL,
        [CountryId] INT NOT NULL,
        [GenreId] INT NOT NULL,
        [PlatformId] INT NOT NULL,
        
        -- Financial Measures
        [GamingRevenueBillionUSD] DECIMAL(18, 2) NOT NULL,
        [EsportsRevenueMillionUSD] DECIMAL(18, 2) NOT NULL,
        [EsportsPrizePoolMillionUSD] DECIMAL(18, 2) NOT NULL,
        
        -- Player Measures
        [ActivePlayersMillion] DECIMAL(18, 2) NOT NULL,
        [EsportsViewersMillion] DECIMAL(18, 2) NOT NULL,
        [AvgSpendingUSD] DECIMAL(18, 2) NOT NULL,
        
        -- Esports Measures
        [EsportsTournamentsCount] INT NOT NULL,
        [ProPlayersCount] INT NOT NULL,
        
        -- Infrastructure Measures
        [InternetPenetrationPercent] DECIMAL(5, 2) NOT NULL,
        [AvgLatencyMs] DECIMAL(10, 2) NOT NULL,
        
        -- Index Measures
        [ARVRAdoptionIndex] DECIMAL(5, 3) NOT NULL,
        [StreamingInfluenceIndex] DECIMAL(5, 3) NOT NULL,
        [CovidImpactIndex] DECIMAL(5, 3) NOT NULL,
        
        -- Demographics Measures
        [FemaleGamerPercent] DECIMAL(5, 2) NOT NULL,
        [MobileGamingShare] DECIMAL(5, 2) NOT NULL,
        
        -- Company Measures
        [GamingCompaniesCount] INT NOT NULL,
        
        -- Metadata
        [ProcessedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        
        -- Foreign Key Constraints
        CONSTRAINT FK_FactGamingData_Year FOREIGN KEY ([YearId]) REFERENCES [dbo].[DimYear]([YearId]),
        CONSTRAINT FK_FactGamingData_Country FOREIGN KEY ([CountryId]) REFERENCES [dbo].[DimCountry]([CountryId]),
        CONSTRAINT FK_FactGamingData_Genre FOREIGN KEY ([GenreId]) REFERENCES [dbo].[DimGenre]([GenreId]),
        CONSTRAINT FK_FactGamingData_Platform FOREIGN KEY ([PlatformId]) REFERENCES [dbo].[DimPlatform]([PlatformId])
    );
    
    -- Indexes for better query performance
    CREATE INDEX IX_FactGamingData_YearId ON [dbo].[FactGamingData]([YearId]);
    CREATE INDEX IX_FactGamingData_CountryId ON [dbo].[FactGamingData]([CountryId]);
    CREATE INDEX IX_FactGamingData_GenreId ON [dbo].[FactGamingData]([GenreId]);
    CREATE INDEX IX_FactGamingData_PlatformId ON [dbo].[FactGamingData]([PlatformId]);
    CREATE INDEX IX_FactGamingData_ProcessedAt ON [dbo].[FactGamingData]([ProcessedAt]);
END
GO

-- ============================================
-- VIEW: Denormalized view for easy querying
-- ============================================

IF EXISTS (SELECT * FROM sys.views WHERE object_id = OBJECT_ID(N'[dbo].[vw_GamingData]'))
    DROP VIEW [dbo].[vw_GamingData];
GO

CREATE VIEW [dbo].[vw_GamingData]
AS
SELECT 
    f.[FactId],
    y.[Year],
    c.[Country],
    c.[Region],
    g.[Genre],
    p.[Platform],
    f.[GamingRevenueBillionUSD],
    f.[EsportsRevenueMillionUSD],
    f.[ActivePlayersMillion],
    f.[EsportsViewersMillion],
    f.[AvgSpendingUSD],
    f.[EsportsTournamentsCount],
    f.[ProPlayersCount],
    f.[InternetPenetrationPercent],
    f.[AvgLatencyMs],
    f.[ARVRAdoptionIndex],
    f.[StreamingInfluenceIndex],
    f.[CovidImpactIndex],
    f.[FemaleGamerPercent],
    f.[MobileGamingShare],
    f.[EsportsPrizePoolMillionUSD],
    f.[GamingCompaniesCount],
    f.[ProcessedAt]
FROM [dbo].[FactGamingData] f
INNER JOIN [dbo].[DimYear] y ON f.[YearId] = y.[YearId]
INNER JOIN [dbo].[DimCountry] c ON f.[CountryId] = c.[CountryId]
INNER JOIN [dbo].[DimGenre] g ON f.[GenreId] = g.[GenreId]
INNER JOIN [dbo].[DimPlatform] p ON f.[PlatformId] = p.[PlatformId];
GO

