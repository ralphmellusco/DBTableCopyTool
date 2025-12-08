/* 
SQL Script to create test databases and tables for DBTableCopy utility
*/

-- Create Source Database
USE master;
GO

IF EXISTS(SELECT * FROM sys.databases WHERE name = 'SourceDB')
DROP DATABASE SourceDB;
GO

CREATE DATABASE SourceDB;
GO

USE SourceDB;
GO

-- Create Connectors table in Source Database
CREATE TABLE Connectors (
    Id INT PRIMARY KEY IDENTITY(1,1),
    ConnectorName NVARCHAR(128),
    ConnectorGUID UNIQUEIDENTIFIER,
    Cron NVARCHAR(128),
    SupportsPeople BIT
);
GO

-- Insert sample data into Source Database
INSERT INTO Connectors (ConnectorName, ConnectorGUID, Cron, SupportsPeople) VALUES 
('Connector A', NEWID(), '0 0 * * *', 1),
('Connector B', NEWID(), '0 1 * * *', 0),
('Connector C', NEWID(), '0 2 * * *', 1),
('Connector D', NEWID(), '0 3 * * *', 1),
('Connector E', NEWID(), '0 4 * * *', 0);
GO

-- Create Destination Database
USE master;
GO

IF EXISTS(SELECT * FROM sys.databases WHERE name = 'DestinationDB')
DROP DATABASE DestinationDB;
GO

CREATE DATABASE DestinationDB;
GO

USE DestinationDB;
GO

-- Create Connectors table in Destination Database
CREATE TABLE Connectors (
    Id INT PRIMARY KEY IDENTITY(1,1),
    ConnectorName NVARCHAR(128),
    ConnectorGUID UNIQUEIDENTIFIER,
    Cron NVARCHAR(128),
    SupportsPeople BIT
);
GO

-- Optional: Insert some initial data to test updates
INSERT INTO Connectors (Id, ConnectorName, ConnectorGUID, Cron, SupportsPeople) VALUES 
(1, 'Old Connector A', NEWID(), '0 0 * * *', 0),
(2, 'Old Connector B', NEWID(), '0 1 * * *', 1);
GO

-- Enable IDENTITY_INSERT to allow explicit values for identity column
SET IDENTITY_INSERT Connectors ON;
GO

-- Reset identity seed to accommodate explicit inserts
DBCC CHECKIDENT('Connectors', RESEED, 10);
GO

-- Disable IDENTITY_INSERT
SET IDENTITY_INSERT Connectors OFF;
GO