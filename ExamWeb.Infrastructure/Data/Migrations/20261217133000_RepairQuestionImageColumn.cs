using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ExamWeb.Infrastructure.Data.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261217133000_RepairQuestionImageColumn")]
    public sealed class RepairQuestionImageColumn : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH(N'dbo.Questions', N'ImageUrl') IS NULL
                    ALTER TABLE [dbo].[Questions] ADD [ImageUrl] nvarchar(max) NULL;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Earlier model snapshots already include this column. Preserve any stored images.
        }
    }
}
