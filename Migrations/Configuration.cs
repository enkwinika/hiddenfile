namespace hiddenfile.Migrations
{
    using System;
    using System.Data.Entity;
    using System.Data.Entity.Migrations;
    using System.Linq;

    internal sealed class Configuration : DbMigrationsConfiguration<hiddenfile.Data.AppDbContext>
    {
        public Configuration()
        {
            AutomaticMigrationsEnabled = true;
            AutomaticMigrationDataLossAllowed = false;
            ContextKey = "hiddenfile.Data.AppDbContext";
        }

        protected override void Seed(hiddenfile.Data.AppDbContext context)
        {
            //  This method will be called after migrating to the latest version.
        }
    }
}
