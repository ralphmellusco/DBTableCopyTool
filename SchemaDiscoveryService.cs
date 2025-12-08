using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;

namespace DBTableCopyTool
{
    public class SchemaDiscoveryService
    {
        public TableSchema DiscoverTableSchema(string connectionString, string tableName, string schemaName)
        {
            var tableSchema = new TableSchema
            {
                TableName = tableName,
                SchemaName = schemaName
            };
            
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                
                // Discover columns
                tableSchema.Columns = DiscoverColumns(connection, tableName, schemaName);
                
                // Discover primary key columns
                tableSchema.PrimaryKeyColumns = DiscoverPrimaryKeyColumns(connection, tableName, schemaName);
                
                // Discover identity columns
                tableSchema.IdentityColumns = DiscoverIdentityColumns(connection, tableName, schemaName);
                
                // Mark primary key and identity columns in the column definitions
                MarkSpecialColumns(tableSchema);
            }
            
            return tableSchema;
        }
        
        private List<ColumnDefinition> DiscoverColumns(SqlConnection connection, string tableName, string schemaName)
        {
            var columns = new List<ColumnDefinition>();
            
            var query = @"
                SELECT 
                    COLUMN_NAME, 
                    DATA_TYPE, 
                    ISNULL(CHARACTER_MAXIMUM_LENGTH, -1) AS CHARACTER_MAXIMUM_LENGTH,
                    CASE WHEN IS_NULLABLE = 'YES' THEN 1 ELSE 0 END AS IS_NULLABLE,
                    COLUMNPROPERTY(OBJECT_ID(QUOTENAME(TABLE_SCHEMA) + '.' + QUOTENAME(TABLE_NAME)), COLUMN_NAME, 'IsIdentity') AS IsIdentity
                FROM INFORMATION_SCHEMA.COLUMNS 
                WHERE TABLE_NAME = @TableName AND TABLE_SCHEMA = @SchemaName
                ORDER BY ORDINAL_POSITION";
            
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@TableName", tableName);
                command.Parameters.AddWithValue("@SchemaName", schemaName);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var column = new ColumnDefinition
                        {
                            ColumnName = reader["COLUMN_NAME"]?.ToString() ?? string.Empty,
                            DataType = reader["DATA_TYPE"]?.ToString() ?? string.Empty,
                            MaxLength = reader["CHARACTER_MAXIMUM_LENGTH"] != DBNull.Value ? Convert.ToInt32(reader["CHARACTER_MAXIMUM_LENGTH"]) : -1,
                            IsNullable = Convert.ToBoolean(reader["IS_NULLABLE"]),
                            IsIdentity = reader["IsIdentity"] != DBNull.Value && Convert.ToBoolean(reader["IsIdentity"])
                        };
                        columns.Add(column);
                    }
                }
            }
            
            return columns;
        }
        
        private List<string> DiscoverPrimaryKeyColumns(SqlConnection connection, string tableName, string schemaName)
        {
            var primaryKeyColumns = new List<string>();
            
            var query = @"
                SELECT COLUMN_NAME 
                FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE kcu
                INNER JOIN INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc 
                    ON kcu.CONSTRAINT_NAME = tc.CONSTRAINT_NAME 
                    AND kcu.TABLE_NAME = tc.TABLE_NAME
                    AND kcu.TABLE_SCHEMA = tc.TABLE_SCHEMA
                WHERE tc.CONSTRAINT_TYPE = 'PRIMARY KEY'
                  AND kcu.TABLE_NAME = @TableName 
                  AND kcu.TABLE_SCHEMA = @SchemaName
                ORDER BY kcu.ORDINAL_POSITION";
            
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@TableName", tableName);
                command.Parameters.AddWithValue("@SchemaName", schemaName);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        primaryKeyColumns.Add(reader["COLUMN_NAME"].ToString() ?? string.Empty);
                    }
                }
            }
            
            return primaryKeyColumns;
        }
        
        private List<string> DiscoverIdentityColumns(SqlConnection connection, string tableName, string schemaName)
        {
            var identityColumns = new List<string>();
            
            var query = @"
                SELECT COLUMN_NAME
                FROM INFORMATION_SCHEMA.COLUMNS 
                WHERE TABLE_NAME = @TableName 
                  AND TABLE_SCHEMA = @SchemaName
                  AND COLUMNPROPERTY(OBJECT_ID(QUOTENAME(TABLE_SCHEMA) + '.' + QUOTENAME(TABLE_NAME)), COLUMN_NAME, 'IsIdentity') = 1";
            
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@TableName", tableName);
                command.Parameters.AddWithValue("@SchemaName", schemaName);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        identityColumns.Add(reader["COLUMN_NAME"].ToString() ?? string.Empty);
                    }
                }
            }
            
            return identityColumns;
        }
        
        private void MarkSpecialColumns(TableSchema tableSchema)
        {
            // Mark primary key columns
            foreach (var pkColumn in tableSchema.PrimaryKeyColumns)
            {
                var column = tableSchema.Columns.Find(c => c.ColumnName.Equals(pkColumn, StringComparison.OrdinalIgnoreCase));
                if (column != null)
                {
                    column.IsPrimaryKey = true;
                }
            }
            
            // Mark identity columns
            foreach (var identityColumn in tableSchema.IdentityColumns)
            {
                var column = tableSchema.Columns.Find(c => c.ColumnName.Equals(identityColumn, StringComparison.OrdinalIgnoreCase));
                if (column != null)
                {
                    column.IsIdentity = true;
                }
            }
        }
    }
}