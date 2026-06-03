namespace hiddenfile.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    [Migration("202605200000000_InitialBaseline")]
    public partial class InitialBaseline : DbMigration
    {
        public override void Up()
        {
            // Baseline migration for existing database schema.
            // No schema changes are made here because the database already contains the current model structure.
        }
        
        public override void Down()
        {
            // No-op.
        }
    }
}
