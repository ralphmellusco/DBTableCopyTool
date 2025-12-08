using System.Collections.Generic;

namespace DBTableCopyTool
{
    public class TableSchema
    {
        public string TableName { get; set; } = string.Empty;
        public string SchemaName { get; set; } = string.Empty;
        public List<ColumnDefinition> Columns { get; set; } = new List<ColumnDefinition>();
        public List<string> PrimaryKeyColumns { get; set; } = new List<string>();
        public List<string> IdentityColumns { get; set; } = new List<string>();
        
        public string FullName => $"[{SchemaName}].[{TableName}]";
    }
}