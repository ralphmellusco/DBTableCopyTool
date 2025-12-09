# Generic Database Table Copier Application

A Windows console application that copies data between any identical SQL Server tables with UPSERT functionality.

## Features

- Works with ANY source table and copy to an identical destination table
- Automatically discovers table schema at runtime
- Handles any number of columns with various data types
- Supports all SQL Server data types via ADO.NET
- Dynamic schema discovery using INFORMATION_SCHEMA views
- Configuration-driven with app.config file
- Data transfer with UPSERT functionality (UPDATE existing records, INSERT new records)
- Schema validation before copying
- Progress reporting and statistics
- High-performance bulk operations using SqlBulkCopy
- Atomic MERGE operations for data consistency
- Transaction-safe operations with automatic rollback on errors
- Identity column handling with SET IDENTITY_INSERT

## Technical Implementation

### Classes

1. **Program** - Main entry point and orchestration
2. **AppConfig** - Configuration management
3. **TableSchema** - Represents table structure with columns, primary keys, and identity columns
4. **ColumnDefinition** - Represents a column with its properties
5. **SchemaDiscoveryService** - Discovers table schemas at runtime
6. **SchemaValidator** - Compares source and destination schemas
7. **DataCopier** - Handles the actual data copying with high-performance bulk operations

### Improved Architecture

The application now uses a production-grade approach for data copying:

1. **Schema Discovery Phase**: 
   - Automatically discovers source table schema using INFORMATION_SCHEMA views
   - Identifies primary keys, identity columns, and data types
   - Validates schema compatibility between source and destination

2. **High-Performance Data Transfer**:
   - Uses `SqlBulkCopy` to efficiently transfer data to a temporary staging table
   - Employs a single `MERGE` statement to perform all UPSERT operations automically
   - Wraps operations in SQL transactions for data consistency

3. **Transaction Management**:
   - All operations are wrapped in SQL transactions
   - Automatic rollback on errors ensures data consistency
   - Proper cleanup of temporary resources

### Configuration

The application uses an app.config file for configuration:

```xml
<appSettings>
    <add key="SourceConnectionString" value="Server=...;Database=...;..." />
    <add key="DestinationConnectionString" value="Server=...;Database=...;..." />
    <add key="SourceTable" value="SourceTableName" />
    <add key="DestinationTable" value="DestTableName" />
    <add key="SourceSchema" value="dbo" />
    <add key="DestinationSchema" value="dbo" />
    <add key="BatchSize" value="1000" />
    <add key="EnableIdentityInsert" value="true" />
</appSettings>
```

## Usage

1. Update the app.config file with your connection strings and table names
2. Build and run the application

## Expected Console Output

```
Table Copier Started
Source: [Server].[Database].[Schema].[Table]
Destination: [Server].[Database].[Schema].[Table]

Schema Discovery:
- Found 8 columns
- Primary Key: Id
- Identity Columns: Id
- Schema validation: PASSED

Data Transfer:
- Rows in source: 1,245
Bulk copying to temp table: [██████████████████████████████████████████████████] 100.0%
Results:
- Successfully inserted: 745 rows
- Successfully updated: 500 rows
- Failed: 0 rows
- Total processed: 1,245 rows
Completed successfully!
```

## Performance Benefits

- Bulk operations are orders of magnitude faster than row-by-row processing
- Minimizes database round trips by using set-based operations
- MERGE statement ensures data consistency with a single database command
- Proper transaction management and resource cleanup

## Dependencies

- .NET 10.0
- Microsoft.Data.SqlClient

## Future Enhancements

1. Command line arguments support
2. Column mapping between source and destination tables
3. Data transformation capabilities
4. Conditional copy with WHERE clause filtering
5. Performance metrics tracking
6. Resumable operations with checkpoint/restart capability