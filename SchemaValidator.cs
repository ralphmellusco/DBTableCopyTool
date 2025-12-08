using System;
using System.Collections.Generic;
using System.Linq;

namespace DBTableCopyTool
{
    public class SchemaValidator
    {
        public SchemaValidationResult ValidateSchemas(TableSchema sourceSchema, TableSchema destSchema)
        {
            var result = new SchemaValidationResult();
            
            // Check if both tables have the same number of columns
            if (sourceSchema.Columns.Count != destSchema.Columns.Count)
            {
                result.IsValid = false;
                result.Errors.Add($"Column count mismatch: Source has {sourceSchema.Columns.Count} columns, destination has {destSchema.Columns.Count} columns");
                return result;
            }
            
            // Check each column
            foreach (var sourceColumn in sourceSchema.Columns)
            {
                var destColumn = destSchema.Columns.FirstOrDefault(c => 
                    c.ColumnName.Equals(sourceColumn.ColumnName, StringComparison.OrdinalIgnoreCase));
                
                if (destColumn == null)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Column '{sourceColumn.ColumnName}' exists in source but not in destination");
                    continue;
                }
                
                // Check data type
                if (!sourceColumn.DataType.Equals(destColumn.DataType, StringComparison.OrdinalIgnoreCase))
                {
                    result.Warnings.Add($"Data type mismatch for column '{sourceColumn.ColumnName}': Source is {sourceColumn.DataType}, destination is {destColumn.DataType}");
                }
                
                // Check nullability (source nullable but destination not nullable is problematic)
                if (sourceColumn.IsNullable && !destColumn.IsNullable)
                {
                    result.Warnings.Add($"Nullability mismatch for column '{sourceColumn.ColumnName}': Source allows NULL but destination does not");
                }
                
                // Check max length for string types
                if (IsStringType(sourceColumn.DataType) && sourceColumn.MaxLength > destColumn.MaxLength && destColumn.MaxLength > 0)
                {
                    result.Warnings.Add($"Max length mismatch for column '{sourceColumn.ColumnName}': Source is {sourceColumn.MaxLength}, destination is {destColumn.MaxLength}");
                }
            }
            
            // Check primary key columns
            if (sourceSchema.PrimaryKeyColumns.Count != destSchema.PrimaryKeyColumns.Count)
            {
                result.Warnings.Add($"Primary key column count mismatch: Source has {sourceSchema.PrimaryKeyColumns.Count}, destination has {destSchema.PrimaryKeyColumns.Count}");
            }
            else
            {
                foreach (var pkColumn in sourceSchema.PrimaryKeyColumns)
                {
                    if (!destSchema.PrimaryKeyColumns.Any(c => 
                        c.Equals(pkColumn, StringComparison.OrdinalIgnoreCase)))
                    {
                        result.Warnings.Add($"Primary key column '{pkColumn}' exists in source but not in destination");
                    }
                }
            }
            
            // Check identity columns
            if (sourceSchema.IdentityColumns.Count != destSchema.IdentityColumns.Count)
            {
                result.Warnings.Add($"Identity column count mismatch: Source has {sourceSchema.IdentityColumns.Count}, destination has {destSchema.IdentityColumns.Count}");
            }
            else
            {
                foreach (var identityColumn in sourceSchema.IdentityColumns)
                {
                    if (!destSchema.IdentityColumns.Any(c => 
                        c.Equals(identityColumn, StringComparison.OrdinalIgnoreCase)))
                    {
                        result.Warnings.Add($"Identity column '{identityColumn}' exists in source but not in destination");
                    }
                }
            }
            
            return result;
        }
        
        private bool IsStringType(string dataType)
        {
            return dataType.Equals("varchar", StringComparison.OrdinalIgnoreCase) ||
                   dataType.Equals("nvarchar", StringComparison.OrdinalIgnoreCase) ||
                   dataType.Equals("char", StringComparison.OrdinalIgnoreCase) ||
                   dataType.Equals("nchar", StringComparison.OrdinalIgnoreCase) ||
                   dataType.Equals("text", StringComparison.OrdinalIgnoreCase) ||
                   dataType.Equals("ntext", StringComparison.OrdinalIgnoreCase);
        }
    }
    
    public class SchemaValidationResult
    {
        public bool IsValid { get; set; } = true;
        public List<string> Errors { get; set; } = new List<string>();
        public List<string> Warnings { get; set; } = new List<string>();
        
        public bool HasErrors => Errors.Count > 0;
        public bool HasWarnings => Warnings.Count > 0;
    }
}