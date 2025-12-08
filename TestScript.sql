/*
Test script to verify DBTableCopy utility functionality
*/

-- Check data in Source Database
USE SourceDB;
GO

SELECT 'Source' as DatabaseName, * FROM Connectors ORDER BY Id;
GO

-- Check data in Destination Database
USE DestinationDB;
GO

SELECT 'Destination' as DatabaseName, * FROM Connectors ORDER BY Id;
GO

-- After running DBTableCopy, check again:

-- Check data in Destination Database after copy
USE DestinationDB;
GO

SELECT 'Destination After Copy' as DatabaseName, * FROM Connectors ORDER BY Id;
GO

-- Count records in both databases
USE SourceDB;
GO
SELECT 'Source Count' as Database, COUNT(*) as RecordCount FROM Connectors;
GO

USE DestinationDB;
GO
SELECT 'Destination Count' as Database, COUNT(*) as RecordCount FROM Connectors;
GO