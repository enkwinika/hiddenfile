namespace hiddenfile.Migrations
{
    using System;
    using System.Data.Entity.Migrations;

    public partial class AddUserBlockedField : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Users", "IsBlocked", c => c.Boolean(nullable: false, defaultValue: false));
        }

        public override void Down()
        {
            DropColumn("dbo.Users", "IsBlocked");
        }
    }
}

