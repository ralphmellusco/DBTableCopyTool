-- Sample SQL script to create test tables for the DBTableCopyTool

-- Create source database and table
USE SourceDB
GO

CREATE TABLE Users (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    Email NVARCHAR(100),
    DateOfBirth DATE,
    IsActive BIT DEFAULT 1,
    CreatedDate DATETIME2 DEFAULT GETDATE()
)
GO

-- Insert sample data
INSERT INTO Users (FirstName, LastName, Email, DateOfBirth, IsActive)
VALUES 
('John', 'Doe', 'john.doe@example.com', '1980-01-15', 1),
('Jane', 'Smith', 'jane.smith@example.com', '1985-03-22', 1),
('Bob', 'Johnson', 'bob.johnson@example.com', '1978-11-08', 0),
('Alice', 'Williams', 'alice.williams@example.com', '1990-07-14', 1),
('Charlie', 'Brown', 'charlie.brown@example.com', '1988-12-03', 1)
GO

-- Create destination database and table (identical structure)
USE DestinationDB
GO

CREATE TABLE Users (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    Email NVARCHAR(100),
    DateOfBirth DATE,
    IsActive BIT DEFAULT 1,
    CreatedDate DATETIME2 DEFAULT GETDATE()
)
GO

-- Insert some existing data to test the UPDATE functionality
INSERT INTO Users (Id, FirstName, LastName, Email, DateOfBirth, IsActive, CreatedDate)
VALUES 
(1, 'John', 'Doe', 'john.doe@example.com', '1980-01-15', 1, '2023-01-01'),
(2, 'Jane', 'Smith', 'jane.smith@example.com', '1985-03-22', 0, '2023-01-01')
GO