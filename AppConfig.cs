namespace DBTableCopyTool
{
    public class AppConfig
    {
        public string SourceConnectionString { get; set; } = string.Empty;
        public string DestinationConnectionString { get; set; } = string.Empty;
        public string SourceTable { get; set; } = string.Empty;
        public string DestinationTable { get; set; } = string.Empty;
        public string SourceSchema { get; set; } = "dbo";
        public string DestinationSchema { get; set; } = "dbo";
        public int BatchSize { get; set; } = 1000;
        public bool EnableIdentityInsert { get; set; } = true;
    }
}