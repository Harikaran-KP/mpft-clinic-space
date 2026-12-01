using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MpftClinicSpace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class IdentityCacheOff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQL Server reserves ~1,000 identity numbers in memory, and the unused ones are lost
            // when the database stops unexpectedly, so request numbers can jump (MPFT-CS-4 -> 1002).
            // Turning the cache off gives the next number every time.
            // This is cosmetic: if the login lacks permission to change it, ignore the error
            // so the app still starts. It runs outside the migration's transaction.
            migrationBuilder.Sql(@"
                BEGIN TRY
                    ALTER DATABASE SCOPED CONFIGURATION SET IDENTITY_CACHE = OFF;
                END TRY
                BEGIN CATCH
                    -- Ignored on purpose (see above).
                END CATCH", suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                BEGIN TRY
                    ALTER DATABASE SCOPED CONFIGURATION SET IDENTITY_CACHE = ON;
                END TRY
                BEGIN CATCH
                END CATCH", suppressTransaction: true);
        }
    }
}
