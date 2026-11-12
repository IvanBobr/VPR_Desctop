using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vpr.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskSolutionAndImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageName",
                table: "Tasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Solution",
                table: "Tasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SolutionImageName",
                table: "Tasks",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageName",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "Solution",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "SolutionImageName",
                table: "Tasks");
        }
    }
}
