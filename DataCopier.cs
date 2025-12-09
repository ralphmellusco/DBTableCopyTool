using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Data;

namespace DBTableCopyTool
{
    public class DataCopier
    {
        private readonly AppConfig _config;
        
        public DataCopier(AppConfig config)
        {
            _config = config;
        }
        
        public void CopyTable(TableSchema sourceSchema, TableSchema destSchema)
        {
            Console.WriteLine("Data Transfer:");
            
            try
            {
                using (var sourceConnection = new SqlConnection(_config.SourceConnectionString))
                using (var destConnection = new SqlConnection(_config.DestinationConnectionString))
                {
                    sourceConnection.Open();
                    destConnection.Open();
                    
                    // Count rows in source
                    var rowCount = GetRowCount(sourceConnection, sourceSchema);
                    Console.WriteLine($"- Rows in source: {rowCount}");
                    
                    // Process data using bulk copy and MERGE for better performance
                    ProcessDataWithBulkCopy(sourceConnection, destConnection, sourceSchema, destSchema, rowCount);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during data transfer: {ex.Message}");
                throw;
            }
        }
        
        private int GetRowCount(SqlConnection connection, TableSchema schema)
        {
            var query = $"SELECT COUNT(*) FROM [{schema.SchemaName}].[{schema.TableName}]";
            
            using (var command = new SqlCommand(query, connection))
            {
                return (int)command.ExecuteScalar();
            }
        }
        
        private void ProcessDataWithBulkCopy(SqlConnection sourceConnection, SqlConnection destConnection, 
            TableSchema sourceSchema, TableSchema destSchema, int totalRows)
        {
            // Create a temporary table name
            var tempTableName = $"#Temp_{sourceSchema.TableName}_{Guid.NewGuid().ToString("N")}";
            
            try
            {
                // Create temporary table in destination database
                CreateTemporaryTable(destConnection, destSchema, tempTableName);
                
                // Use SqlBulkCopy to transfer data to temporary table
                using (var transaction = destConnection.BeginTransaction())
                {
                    try
                    {
                        // Bulk copy data to temporary table
                        BulkCopyToTempTable(sourceConnection, destConnection, transaction, sourceSchema, tempTableName, totalRows);
                        
                        // Perform MERGE operation from temp table to destination table
                        var mergeStats = PerformMergeOperation(destConnection, transaction, sourceSchema, destSchema, tempTableName);
                        
                        // Commit transaction
                        transaction.Commit();
                        
                        // Display results
                        Console.WriteLine($"Results:");
                        Console.WriteLine($"- Successfully inserted: {mergeStats.Inserted} rows");
                        Console.WriteLine($"- Successfully updated: {mergeStats.Updated} rows");
                        Console.WriteLine($"- Failed: 0 rows");
                        Console.WriteLine($"- Total processed: {totalRows} rows");
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
            finally
            {
                // Clean up temporary table
                DropTemporaryTable(destConnection, tempTableName);
            }
        }
        
        private void CreateTemporaryTable(SqlConnection connection, TableSchema schema, string tempTableName)
        {
            var columnDefinitions = new List<string>();
            
            foreach (var column in schema.Columns)
            {
                var columnDef = BuildColumnDefinition(column);
                // For identity columns in temp table, we don't want them to be identity columns
                // We want to be able to insert values into them
                if (column.IsIdentity)
                {
                    columnDef = columnDef.Replace(" IDENTITY(1,1)", ""); // Remove identity specification if present
                }
                columnDefinitions.Add($"[{column.ColumnName}] {columnDef}");
            }
            
            var createTableSql = $"CREATE TABLE {tempTableName} ({string.Join(", ", columnDefinitions)})";
            
            using (var command = new SqlCommand(createTableSql, connection))
            {
                command.ExecuteNonQuery();
            }
        }
        
        private string BuildColumnDefinition(ColumnDefinition column)
        {
            var definition = new StringBuilder();
            
            // Map common SQL Server data types
            switch (column.DataType.ToLower())
            {
                case "int":
                case "integer":
                    definition.Append("INT");
                    break;
                case "bigint":
                    definition.Append("BIGINT");
                    break;
                case "smallint":
                    definition.Append("SMALLINT");
                    break;
                case "tinyint":
                    definition.Append("TINYINT");
                    break;
                case "bit":
                    definition.Append("BIT");
                    break;
                case "decimal":
                case "numeric":
                    definition.Append("DECIMAL(18,2)"); // Default precision and scale
                    break;
                case "money":
                    definition.Append("MONEY");
                    break;
                case "smallmoney":
                    definition.Append("SMALLMONEY");
                    break;
                case "float":
                    definition.Append("FLOAT");
                    break;
                case "real":
                    definition.Append("REAL");
                    break;
                case "datetime":
                    definition.Append("DATETIME");
                    break;
                case "datetime2":
                    definition.Append("DATETIME2");
                    break;
                case "date":
                    definition.Append("DATE");
                    break;
                case "time":
                    definition.Append("TIME");
                    break;
                case "smalldatetime":
                    definition.Append("SMALLDATETIME");
                    break;
                case "char":
                    definition.Append($"CHAR({(column.MaxLength > 0 ? column.MaxLength : 1)})");
                    break;
                case "varchar":
                    if (column.MaxLength == -1)
                        definition.Append("VARCHAR(MAX)");
                    else
                        definition.Append($"VARCHAR({(column.MaxLength > 0 ? column.MaxLength : 1)})");
                    break;
                case "nchar":
                    definition.Append($"NCHAR({(column.MaxLength > 0 ? column.MaxLength : 1)})");
                    break;
                case "nvarchar":
                    if (column.MaxLength == -1)
                        definition.Append("NVARCHAR(MAX)");
                    else
                        definition.Append($"NVARCHAR({(column.MaxLength > 0 ? column.MaxLength : 1)})");
                    break;
                case "text":
                    definition.Append("TEXT");
                    break;
                case "ntext":
                    definition.Append("NTEXT");
                    break;
                case "uniqueidentifier":
                    definition.Append("UNIQUEIDENTIFIER");
                    break;
                default:
                    // For unknown types, default to NVARCHAR(MAX)
                    definition.Append("NVARCHAR(MAX)");
                    break;
            }
            
            // Add NULL/NOT NULL constraint
            if (!column.IsNullable)
            {
                definition.Append(" NOT NULL");
            }
            
            // Add identity specification for identity columns (but not in temp tables)
            // We handle this when creating the actual destination table, not the temp table
            // For temp tables, we remove identity to allow inserting values
            
            return definition.ToString();
        }
        
        private void BulkCopyToTempTable(SqlConnection sourceConnection, SqlConnection destConnection, SqlTransaction transaction,
            TableSchema sourceSchema, string tempTableName, int totalRows)
        {
            // Build SELECT query with proper ordering by primary key
            var orderByClause = sourceSchema.PrimaryKeyColumns.Any() ?
                $"ORDER BY {string.Join(", ", sourceSchema.PrimaryKeyColumns.Select(col => $"[{col}]"))}" :
                ""; // Fallback if no primary key (shouldn't happen in practice)
            
            var selectQuery = $"SELECT * FROM [{sourceSchema.SchemaName}].[{sourceSchema.TableName}] {orderByClause}";
            
            using (var sourceCommand = new SqlCommand(selectQuery, sourceConnection))
            using (var reader = sourceCommand.ExecuteReader())
            {
                using (var bulkCopy = new SqlBulkCopy(destConnection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = tempTableName;
                    bulkCopy.BatchSize = _config.BatchSize;
                    
                    // Map columns explicitly
                    foreach (var column in sourceSchema.Columns)
                    {
                        bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
                    }
                    
                    // Show progress during bulk copy
                    bulkCopy.SqlRowsCopied += (sender, e) =>
                    {
                        var progress = (double)e.RowsCopied / totalRows * 100;
                        Console.Write($"\rBulk copying to temp table: [{new string('█', (int)(progress / 2))}{new string(' ', 50 - (int)(progress / 2))}] {progress:F1}%");
                    };
                    
                    bulkCopy.NotifyAfter = Math.Max(1, _config.BatchSize / 10); // Notify every 10% of batch size
                    
                    bulkCopy.WriteToServer(reader);
                    Console.WriteLine(); // New line after progress
                }
            }
        }
        
        private MergeStatistics PerformMergeOperation(SqlConnection connection, SqlTransaction transaction,
            TableSchema sourceSchema, TableSchema destSchema, string tempTableName)
        {
            var stats = new MergeStatistics();
            
            // Build the MERGE statement with OUTPUT clause to capture insert/update counts
            var mergeSql = BuildMergeStatementWithOutput(sourceSchema, destSchema, tempTableName);
            
            using (var command = new SqlCommand(mergeSql, connection, transaction))
            {
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var action = reader["Action"]?.ToString();
                        switch (action)
                        {
                            case "INSERT":
                                stats.Inserted++;
                                break;
                            case "UPDATE":
                                stats.Updated++;
                                break;
                        }
                    }
                }
            }
            
            return stats;
        }
        
        private string BuildMergeStatementWithOutput(TableSchema sourceSchema, TableSchema destSchema, string tempTableName)
        {
            var targetTable = $"[{destSchema.SchemaName}].[{destSchema.TableName}]";
            var sourceTable = tempTableName;
            
            // Build join condition based on primary keys
            var joinConditions = new List<string>();
            foreach (var pkColumn in destSchema.PrimaryKeyColumns)
            {
                joinConditions.Add($"Target.[{pkColumn}] = Source.[{pkColumn}]");
            }
            
            // Build SET clause for updates (non-PK, non-identity columns)
            var setColumns = new List<string>();
            foreach (var column in destSchema.Columns)
            {
                if (!column.IsPrimaryKey && !column.IsIdentity)
                {
                    setColumns.Add($"[{column.ColumnName}] = Source.[{column.ColumnName}]");
                }
            }
            
            // Build INSERT column lists (excluding identity columns if needed)
            var insertColumnList = destSchema.Columns.Where(c => !c.IsIdentity || _config.EnableIdentityInsert).ToList();
            var insertColumns = string.Join(", ", insertColumnList.Select(c => $"[{c.ColumnName}]"));
            var sourceColumns = string.Join(", ", insertColumnList.Select(c => $"Source.[{c.ColumnName}]"));
            
            // Construct the full MERGE statement with OUTPUT clause
            var mergeSql = new StringBuilder();
            
            // Handle IDENTITY_INSERT if needed
            if (destSchema.IdentityColumns.Any() && _config.EnableIdentityInsert)
            {
                mergeSql.AppendLine($"SET IDENTITY_INSERT {targetTable} ON;");
            }
            
            mergeSql.AppendLine($"MERGE {targetTable} AS Target");
            mergeSql.AppendLine($"USING {sourceTable} AS Source");
            mergeSql.AppendLine($"ON {string.Join(" AND ", joinConditions)}");
            
            if (setColumns.Any())
            {
                mergeSql.AppendLine($"WHEN MATCHED THEN");
                mergeSql.AppendLine($"  UPDATE SET {string.Join(", ", setColumns)}");
            }
            
            mergeSql.AppendLine($"WHEN NOT MATCHED BY TARGET THEN");
            mergeSql.AppendLine($"  INSERT ({insertColumns})");
            mergeSql.AppendLine($"  VALUES ({sourceColumns})");
            mergeSql.AppendLine($"OUTPUT $action AS Action;");
            
            // Turn off IDENTITY_INSERT if we turned it on
            if (destSchema.IdentityColumns.Any() && _config.EnableIdentityInsert)
            {
                mergeSql.AppendLine($"SET IDENTITY_INSERT {targetTable} OFF;");
            }
            
            return mergeSql.ToString();
        }
        
        private void DropTemporaryTable(SqlConnection connection, string tempTableName)
        {
            try
            {
                var dropSql = $"IF OBJECT_ID('tempdb..{tempTableName}') IS NOT NULL DROP TABLE {tempTableName}";
                using (var command = new SqlCommand(dropSql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
            catch
            {
                // Ignore errors when dropping temp table
            }
        }
    }
    
    public class MergeStatistics
    {
        public int Inserted { get; set; }
        public int Updated { get; set; }
    }
}