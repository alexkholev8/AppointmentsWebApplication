using Google.Protobuf.Collections;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Services.Description;
using static Mysqlx.Expect.Open.Types.Condition.Types;

namespace AppointmentsWebApplication.GlobalData
{
    public static class AppSettings
    {
        public static bool isDataBaseExist = false;
        public static bool isTableAppExist = false;
        public static bool isTableErrExist = false;
        
        public const string DBO_FATAL_ERROR = "FAILED TO CREATE DATABASE";
        public const string TBL_FATAL_ERROR = "FAILED TO CREATE THE TABLE";
        public const string DBO_GENER_ERROR = "Unknown or unsupported database type";
        public const string SAVE_APPS_ERROR = "SaveAppointments failed: ";
        public const string SAVE_ERRS_ERROR = "SaveErrorLog failed: ";

        public static readonly string [] SQL_CONN_FAILED = { "SQL Server connection failed: ", "MySQL connection failed: " };
    }

    internal static class DbSettings
    {
        internal const string mysqlConnStr = "Server=localhost;Database=DB_APPOINTMENTS;Uid=root;Pwd=yourpassword;";
        internal const string mssqlConnStr = "Server=localhost;Database=DB_APPOINTMENTS;Trusted_Connection=True;";

        // variant without record existance check:
        /*
        internal const string InsertAppointmentsSql = @"
            INSERT INTO Appointments (AppId, AppDate, IsActive, DiaryInternalId, DiaryInternalName, PatientNumber, FullName, 
                Gender, BirthDate, Phone, ClinicInternalIdNumber, ClinicInternalIdName, ClinicName, Age)                
            VALUES (@AppId, @AppDate, @IsActive, @DiaryInternalId, @DiaryInternalName, @PatientNumber, @FullName,
                @Gender, @BirthDate, @Phone, @ClinicInternalIdNumber, @ClinicInternalIdName, @ClinicName,  @Age)";
        */

        // variant with record existance check: 
        internal const string InsertAppointmentsMsSql = @"IF NOT EXISTS (SELECT 1 FROM Appointments 
            WHERE AppId = @AppId AND PatientNumber=@PatientNumber)
            INSERT INTO Appointments (AppId, AppDate, IsActive, DiaryInternalId, DiaryInternalName, PatientNumber, 
                FullName, Gender, BirthDate, Phone, ClinicInternalIdNumber, ClinicInternalIdName, ClinicName, Age)               
            VALUES (@AppId, @AppDate, @IsActive, @DiaryInternalId, @DiaryInternalName, @PatientNumber, @FullName,
                @Gender, @BirthDate, @Phone, @ClinicInternalIdNumber, @ClinicInternalIdName, @ClinicName, @Age)
            ELSE UPDATE Appointments SET
                AppDate=@AppDate, IsActive=@IsActive, DiaryInternalId=@DiaryInternalId, DiaryInternalName=@DiaryInternalName,
                FullName=@FullName, Gender=@Gender, BirthDate=@BirthDate, Phone=@Phone, ClinicInternalIdNumber=@ClinicInternalIdNumber, 
                ClinicInternalIdName=@ClinicInternalIdName, ClinicName=@ClinicName, Age=@Age
            WHERE AppId = @AppId AND PatientNumber=@PatientNumber";

        internal const string InsertAppointmentsMySql = @"
            INSERT INTO Appointments (AppId, AppDate, IsActive, DiaryInternalId, DiaryInternalName, PatientNumber, 
                FullName, Gender, BirthDate, Phone, ClinicInternalIdNumber, ClinicInternalIdName, ClinicName, Age)
            VALUES (@AppId, @AppDate, @IsActive, @DiaryInternalId, @DiaryInternalName, @PatientNumber, @FullName, 
                @Gender, @BirthDate, @Phone, @ClinicInternalIdNumber, @ClinicInternalIdName, @ClinicName, @Age)
            ON DUPLICATE KEY UPDATE
                AppDate=@AppDate, IsActive=@IsActive, DiaryInternalId=@DiaryInternalId, DiaryInternalName=@DiaryInternalName,
                FullName=@FullName, Gender=@Gender, BirthDate=@BirthDate, Phone=@Phone, ClinicInternalIdNumber=@ClinicInternalIdNumber,
                ClinicInternalIdName=@ClinicInternalIdName, ClinicName=@ClinicName, Age=@Age";

        internal const string SelectAppointmentsSql = "SELECT * FROM Appointments";
        internal const string SelectErrorsSql = "SELECT * FROM Errors ORDER BY CreatedAt DESC";

        internal const string InsertErrorMsSql = @"IF NOT EXISTS (SELECT 1 FROM Errors
            WHERE AppId = @AppId AND PatientNumber = @PatientNumber)
            INSERT INTO Errors (Message, CreatedAt, AppId, PatientNumber)
            VALUES (@Message, GETDATE(), @AppId, @PatientNumber)
            ELSE UPDATE Errors SET CreatedAt = GETDATE()
            WHERE AppId = @AppId AND PatientNumber = @PatientNumber";

        internal const string InsertErrorMySql = @"INSERT INTO Errors (Message, CreatedAt, AppId, PatientNumber)
            VALUES (@Message, NOW(), @AppId, @PatientNumber)
            ON DUPLICATE KEY UPDATE CreatedAt = NOW();";

        internal const string CheckTabAppointmentsMsSql = @"IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Appointments' AND xtype='U')
            CREATE TABLE Appointments (
                    AppId INT PRIMARY KEY,
                    AppDate DATETIME,
                    IsActive BIT,
                    DiaryInternalId INT,
                    DiaryInternalName NVARCHAR(50),
                    PatientNumber INT,
                    FullName NVARCHAR(100),
                    Gender NVARCHAR(10),
                    BirthDate DATE,
                    Phone NVARCHAR(10),
                    ClinicInternalIdNumber INT,
                    ClinicInternalIdName NVARCHAR(50),
                    ClinicName NVARCHAR(50),
                    Age INT
            );";

        internal const string CheckTabAppointmentsMySql = @"
                CREATE TABLE IF NOT EXISTS Appointments (
                    AppId INT PRIMARY KEY,
                    AppDate DATETIME,
                    IsActive BOOLEAN,
                    DiaryInternalId INT,
                    DiaryInternalName VARCHAR(50),
                    PatientNumber INT,
                    FullName VARCHAR(100),
                    Gender VARCHAR(10),
                    BirthDate DATE,
                    Phone VARCHAR(20),
                    ClinicInternalIdNumber INT,
                    ClinicInternalIdName VARCHAR(50),
                    ClinicName VARCHAR(255),
                    Age INT
                );";

        internal const string CheckTabErrorsMsSql = @"IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Errors' AND xtype='U')
            CREATE TABLE Errors (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                Message NVARCHAR(1024),
                CreatedAt DATETIME DEFAULT GETDATE(),
                AppId INT NOT NULL DEFAULT(0), 
                PatientNumber INT NOT NULL DEFAULT(0),
                CONSTRAINT uq_errors_appid_patient UNIQUE (AppId, PatientNumber)
            )";

        internal const string CheckTabErrorsMySql = @"CREATE TABLE IF NOT EXISTS Errors(
                Id INT AUTO_INCREMENT PRIMARY KEY,
                Message VARCHAR(1024),
                CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                AppId INT DEFAULT 0, 
                PatientNumber INT DEFAULT 0,
                UNIQUE KEY uq_errors_appid_patient (AppId, PatientNumber)
            )";

        internal const string DeleteFromAppointmentsSql = "DELETE FROM Appointments";
        internal const string DeleteFromErrorsSql = "DELETE FROM Errors";

        internal static string TargetDatabase = "DB_APPOINTMENTS";

        internal static string [] TABLES = { "AppointmentsTable", "ErrorsTable" };

        // OLD VERSION
        //internal const string InsertErrorSql = @"INSERT INTO Errors(Message, AppId, PatientNumber) 
        //    VALUES(@Message, @AppId, @PatientNumber)";
    }

    internal static class MailSettings
    {
        internal const int PRIMARY_PORT = 587;
        internal const int SECONDARY_PORT = 25;
        internal const int MIN_TIMEOUT = 60000;
    }
}