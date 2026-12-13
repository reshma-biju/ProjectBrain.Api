
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectBrain.Api.Migrations
{
    /// <inheritdoc />
    public partial class CreateProjectSummaryView : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Update the Projects Category check constraint to match
            // the latest Fluent API configuration using shared constants.
            migrationBuilder.DropCheckConstraint(
                name: "CK_Projects_Category",
                schema: "dbo",
                table: "Projects");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Projects_Category",
                schema: "dbo",
                table: "Projects",
                sql: "[Category] IN ('Web App', 'Mobile App', 'AI / Chatbot', 'API / Backend', 'Learning', 'Other')");

            // Create the SQL View that provides aggregated project summaries.
            migrationBuilder.Sql("""
                CREATE VIEW dbo.vw_ProjectSummary
                AS
                WITH ItemSummary AS
                (
                    SELECT
                        ProjectId,
                        COUNT(*) AS TotalItems,
                        SUM(CASE WHEN Status = 'captured' THEN 1 ELSE 0 END) AS CapturedCount,
                        SUM(CASE WHEN Status = 'backlog' THEN 1 ELSE 0 END) AS BacklogCount,
                        SUM(CASE WHEN Status = 'in-progress' THEN 1 ELSE 0 END) AS InProgressCount,
                        SUM(CASE WHEN Status = 'done' THEN 1 ELSE 0 END) AS CompletedCount
                    FROM dbo.Items
                    GROUP BY ProjectId
                ),
                NoteSummary AS
                (
                    SELECT
                        ProjectId,
                        COUNT(*) AS TotalNotes
                    FROM dbo.Notes
                    GROUP BY ProjectId
                )
                SELECT
                    p.Id AS ProjectId,
                    p.UserId,
                    p.Name,
                    p.Description,
                    p.Category,
                    p.IsPinned,
                    p.CreatedAt,
                    p.UpdatedAt,
                    COALESCE(i.TotalItems, 0) AS TotalItems,
                    COALESCE(i.CapturedCount, 0) AS CapturedCount,
                    COALESCE(i.BacklogCount, 0) AS BacklogCount,
                    COALESCE(i.InProgressCount, 0) AS InProgressCount,
                    COALESCE(i.CompletedCount, 0) AS CompletedCount,
                    CAST(
                        CASE
                            WHEN COALESCE(i.TotalItems, 0) = 0 THEN 0
                            ELSE COALESCE(i.CompletedCount, 0) * 100.0 / i.TotalItems
                        END
                        AS DECIMAL(5, 2)
                    ) AS Progress,
                    COALESCE(n.TotalNotes, 0) AS TotalNotes
                FROM dbo.Projects p
                LEFT JOIN ItemSummary i ON p.Id = i.ProjectId
                LEFT JOIN NoteSummary n ON p.Id = n.ProjectId;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Remove the ProjectSummary View.
            migrationBuilder.Sql("""
                DROP VIEW dbo.vw_ProjectSummary;
                """);

            // Restore the previous Projects Category check constraint.
            migrationBuilder.DropCheckConstraint(
                name: "CK_Projects_Category",
                schema: "dbo",
                table: "Projects");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Projects_Category",
                schema: "dbo",
                table: "Projects",
                sql: "Category IN ('Web App', 'Mobile App', 'AI / Chatbot', 'API / Backend', 'Learning', 'Other')");
        }
    }
}
