using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CandidateSearch.Api.Migrations
{
    public partial class AddLocationTrigramIndex : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Enable PostgreSQL trigram extension
            migrationBuilder.Sql(
                "CREATE EXTENSION IF NOT EXISTS pg_trgm;"
            );

            // Create GIN index for faster location substring searches
            migrationBuilder.Sql(@"
                CREATE INDEX IF NOT EXISTS ix_candidates_location_trgm
                ON public.""Candidates""
                USING GIN (""Location"" gin_trgm_ops);
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Remove the index if the migration is rolled back
            migrationBuilder.Sql(
                "DROP INDEX IF EXISTS public.ix_candidates_location_trgm;"
            );
        }
    }
}