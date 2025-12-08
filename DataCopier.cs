using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Text;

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
                    
                    // Process data in batches
                    ProcessDataInBatches(sourceConnection, destConnection, sourceSchema, destSchema, rowCount);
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
        
        private void ProcessDataInBatches(SqlConnection sourceConnection, SqlConnection destConnection, 
            TableSchema sourceSchema, TableSchema destSchema, int totalRows)
        {
            var offset = 0;
            var batchSize = _config.BatchSize;
            var totalProcessed = 0;
            var totalInserted = 0;
            var totalUpdated = 0;
            
            // Build SELECT query with ORDER BY primary key for consistent batching
            var selectQuery = BuildSelectQuery(sourceSchema);
            
            while (offset < totalRows)
            {
                var batchData = FetchBatchData(sourceConnection, selectQuery, offset, batchSize);
                
                foreach (var row in batchData)
                {
                    var result = ProcessRow(destConnection, sourceSchema, destSchema, row);
                    totalProcessed++;
                    
                    switch (result)
                    {
                        case RowProcessResult.Inserted:
                            totalInserted++;
                            break;
                        case RowProcessResult.Updated:
                            totalUpdated++;
                            break;
                    }
                    
                    // Show progress
                    if (totalProcessed % 100 == 0 || totalProcessed == totalRows)
                    {
                        var progress = (double)totalProcessed / totalRows * 100;
                        Console.Write($"\rProgress: [{new string('█', (int)(progress / 2))}{new string(' ', 50 - (int)(progress / 2))}] {progress:F1}%");
                    }
                }
                
                offset += batchSize;
            }
            
            Console.WriteLine(); // New line after progress bar
            Console.WriteLine($"Results:");
            Console.WriteLine($"- Successfully inserted: {totalInserted} rows");
            Console.WriteLine($"- Successfully updated: {totalUpdated} rows");
            Console.WriteLine($"- Failed: {totalRows - totalProcessed} rows");
            Console.WriteLine($"- Total processed: {totalProcessed} rows");
        }
        
        private List<Dictionary<string, object>> FetchBatchData(SqlConnection connection, string query, int offset, int batchSize)
        {
            var batchData = new List<Dictionary<string, object>>();
            
            // Add OFFSET and FETCH to query for batching
            var batchQuery = $"{query} ORDER BY (SELECT NULL) OFFSET {offset} ROWS FETCH NEXT {batchSize} ROWS ONLY";
            
            using (var command = new SqlCommand(batchQuery, connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    var rowData = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        var columnName = reader.GetName(i);
                        if (columnName != null)
                        {
                            var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                            rowData[columnName] = value ?? DBNull.Value;
                        }
                    }
                    batchData.Add(rowData);
                }
            }
            
            return batchData;
        }
        
        private RowProcessResult ProcessRow(SqlConnection destConnection, TableSchema sourceSchema, TableSchema destSchema, Dictionary<string, object> rowData)
        {
            try
            {
                // Check if row exists
                if (RowExists(destConnection, destSchema, rowData))
                {
                    // Update existing row
                    UpdateRow(destConnection, destSchema, rowData);
                    return RowProcessResult.Updated;
                }
                else
                {
                    // Insert new row
                    InsertRow(destConnection, destSchema, rowData);
                    return RowProcessResult.Inserted;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing row: {ex.Message}");
                return RowProcessResult.Failed;
            }
        }
        
        private bool RowExists(SqlConnection connection, TableSchema schema, Dictionary<string, object> rowData)
        {
            var whereClause = BuildWhereClause(schema, rowData);
            var query = $"SELECT COUNT(*) FROM [{schema.SchemaName}].[{schema.TableName}] WHERE {whereClause}";
            
            using (var command = new SqlCommand(query, connection))
            {
                // Add parameters for WHERE clause
                foreach (var pkColumn in schema.PrimaryKeyColumns)
                {
                    command.Parameters.AddWithValue($"@where_{pkColumn}", rowData[pkColumn] ?? DBNull.Value);
                }
                
                var count = (int)command.ExecuteScalar();
                return count > 0;
            }
        }
        
        private void UpdateRow(SqlConnection connection, TableSchema schema, Dictionary<string, object> rowData)
        {
            var setClause = BuildSetClause(schema);
            var whereClause = BuildWhereClause(schema, rowData);
            
            var query = $"UPDATE [{schema.SchemaName}].[{schema.TableName}] SET {setClause} WHERE {whereClause}";
            
            using (var command = new SqlCommand(query, connection))
            {
                // Add parameters for SET clause (non-PK, non-identity columns)
                foreach (var column in schema.Columns)
                {
                    if (!column.IsPrimaryKey && !column.IsIdentity)
                    {
                        command.Parameters.AddWithValue($"@{column.ColumnName}", rowData[column.ColumnName] ?? DBNull.Value);
                    }
                }
                
                // Add parameters for WHERE clause (PK columns)
                foreach (var pkColumn in schema.PrimaryKeyColumns)
                {
                    command.Parameters.AddWithValue($"@where_{pkColumn}", rowData[pkColumn] ?? DBNull.Value);
                }
                
                command.ExecuteNonQuery();
            }
        }
        
        private void InsertRow(SqlConnection connection, TableSchema schema, Dictionary<string, object> rowData)
        {
            var enableIdentityInsert = _config.EnableIdentityInsert && schema.IdentityColumns.Count > 0;
            
            try
            {
                // Enable IDENTITY_INSERT if needed
                if (enableIdentityInsert)
                {
                    var identityInsertQuery = $"SET IDENTITY_INSERT [{schema.SchemaName}].[{schema.TableName}] ON";
                    using (var command = new SqlCommand(identityInsertQuery, connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }
                
                var columns = string.Join(", ", schema.Columns.Select(c => $"[{c.ColumnName}]"));
                var parameters = string.Join(", ", schema.Columns.Select(c => $"@{c.ColumnName}"));
                
                var query = $"INSERT INTO [{schema.SchemaName}].[{schema.TableName}] ({columns}) VALUES ({parameters})";
                
                using (var command = new SqlCommand(query, connection))
                {
                    // Add parameters for all columns
                    foreach (var column in schema.Columns)
                    {
                        command.Parameters.AddWithValue($"@{column.ColumnName}", rowData[column.ColumnName] ?? DBNull.Value);
                    }
                    
                    command.ExecuteNonQuery();
                }
            }
            finally
            {
                // Disable IDENTITY_INSERT if it was enabled
                if (enableIdentityInsert)
                {
                    var identityInsertQuery = $"SET IDENTITY_INSERT [{schema.SchemaName}].[{schema.TableName}] OFF";
                    using (var command = new SqlCommand(identityInsertQuery, connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }
            }
        }
        
        private string BuildSelectQuery(TableSchema schema)
        {
            var columns = string.Join(", ", schema.Columns.Select(c => $"[{c.ColumnName}]"));
            return $"SELECT {columns} FROM [{schema.SchemaName}].[{schema.TableName}]";
        }
        
        private string BuildSetClause(TableSchema schema)
        {
            var setParts = new List<string>();
            foreach (var column in schema.Columns)
            {
                if (!column.IsPrimaryKey && !column.IsIdentity)
                {
                    setParts.Add($"[{column.ColumnName}] = @{column.ColumnName}");
                }
            }
            return string.Join(", ", setParts);
        }
        
        private string BuildWhereClause(TableSchema schema, Dictionary<string, object> rowData)
        {
            var whereParts = new List<string>();
            foreach (var pkColumn in schema.PrimaryKeyColumns)
            {
                whereParts.Add($"[{pkColumn}] = @where_{pkColumn}");
            }
            return string.Join(" AND ", whereParts);
        }
    }
    
    public enum RowProcessResult
    {
        Inserted,
        Updated,
        Failed
    }
}