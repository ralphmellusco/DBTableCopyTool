using System;
using System.Configuration;
using System.Linq;

namespace DBTableCopyTool
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Table Copier Started");
            
            try
            {
                // Load configuration
                var config = LoadConfiguration();
                
                Console.WriteLine($"Source: [Server].[Database].[{config.SourceSchema}].[{config.SourceTable}]");
                Console.WriteLine($"Destination: [Server].[Database].[{config.DestinationSchema}].[{config.DestinationTable}]");
                Console.WriteLine();
                
                // Discover schemas
                Console.WriteLine("Schema Discovery:");
                var schemaDiscovery = new SchemaDiscoveryService();
                
                var sourceSchema = schemaDiscovery.DiscoverTableSchema(
                    config.SourceConnectionString, 
                    config.SourceTable, 
                    config.SourceSchema);
                
                var destSchema = schemaDiscovery.DiscoverTableSchema(
                    config.DestinationConnectionString, 
                    config.DestinationTable, 
                    config.DestinationSchema);
                
                Console.WriteLine($"- Found {sourceSchema.Columns.Count} columns");
                Console.WriteLine($"- Primary Key: {string.Join(", ", sourceSchema.PrimaryKeyColumns)}");
                Console.WriteLine($"- Identity Columns: {string.Join(", ", sourceSchema.IdentityColumns)}");
                
                // Validate schemas
                var validator = new SchemaValidator();
                var validationResult = validator.ValidateSchemas(sourceSchema, destSchema);
                
                if (validationResult.HasErrors)
                {
                    Console.WriteLine("- Schema validation: FAILED");
                    foreach (var error in validationResult.Errors)
                    {
                        Console.WriteLine($"  ERROR: {error}");
                    }
                    return;
                }
                else if (validationResult.HasWarnings)
                {
                    Console.WriteLine("- Schema validation: PASSED with warnings");
                    foreach (var warning in validationResult.Warnings)
                    {
                        Console.WriteLine($"  WARNING: {warning}");
                    }
                }
                else
                {
                    Console.WriteLine("- Schema validation: PASSED");
                }
                
                Console.WriteLine();
                
                // Copy data
                var dataCopier = new DataCopier(config);
                dataCopier.CopyTable(sourceSchema, destSchema);
                
                Console.WriteLine("Completed successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine("Application terminated with errors.");
            }
        }
        
        static AppConfig LoadConfiguration()
        {
            var config = new AppConfig();
            
            try
            {
                config.SourceConnectionString = ConfigurationManager.AppSettings["SourceConnectionString"] ?? config.SourceConnectionString;
                config.DestinationConnectionString = ConfigurationManager.AppSettings["DestinationConnectionString"] ?? config.DestinationConnectionString;
                config.SourceTable = ConfigurationManager.AppSettings["SourceTable"] ?? config.SourceTable;
                config.DestinationTable = ConfigurationManager.AppSettings["DestinationTable"] ?? config.DestinationTable;
                config.SourceSchema = ConfigurationManager.AppSettings["SourceSchema"] ?? config.SourceSchema;
                config.DestinationSchema = ConfigurationManager.AppSettings["DestinationSchema"] ?? config.DestinationSchema;
                
                if (int.TryParse(ConfigurationManager.AppSettings["BatchSize"], out int batchSize))
                {
                    config.BatchSize = batchSize;
                }
                
                if (bool.TryParse(ConfigurationManager.AppSettings["EnableIdentityInsert"], out bool enableIdentityInsert))
                {
                    config.EnableIdentityInsert = enableIdentityInsert;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not load configuration from app.config: {ex.Message}");
                Console.WriteLine("Using default configuration values.");
            }
            
            return config;
        }
    }
}