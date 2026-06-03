namespace hiddenfile.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    [Migration("202605210000000_AddUserContactFields")]
    public partial class AddUserContactFields : DbMigration
    {
        public override void Up()
        {
            Sql(@"IF COL_LENGTH('dbo.Users', 'FullName') IS NULL
                    ALTER TABLE dbo.Users ADD FullName NVARCHAR(MAX) NULL;
                IF COL_LENGTH('dbo.Users', 'PhoneNumber') IS NULL
                    ALTER TABLE dbo.Users ADD PhoneNumber NVARCHAR(MAX) NULL;");

            Sql(@"IF OBJECT_ID('dbo.AuditLogs', 'U') IS NULL
                    CREATE TABLE dbo.AuditLogs (
                        Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                        ShareId UNIQUEIDENTIFIER NULL,
                        Action NVARCHAR(MAX) NULL,
                        IPAddress NVARCHAR(MAX) NULL,
                        UserAgent NVARCHAR(MAX) NULL,
                        Location NVARCHAR(MAX) NULL,
                        Timestamp DATETIME NOT NULL DEFAULT GETUTCDATE()
                    );");
        }
        
        public override void Down()
        {
            Sql(@"IF COL_LENGTH('dbo.Users', 'FullName') IS NOT NULL
                    ALTER TABLE dbo.Users DROP COLUMN FullName;
                IF COL_LENGTH('dbo.Users', 'PhoneNumber') IS NOT NULL
                    ALTER TABLE dbo.Users DROP COLUMN PhoneNumber;");

            Sql(@"IF OBJECT_ID('dbo.AuditLogs', 'U') IS NOT NULL
                    DROP TABLE dbo.AuditLogs;");
        }
    }
}
