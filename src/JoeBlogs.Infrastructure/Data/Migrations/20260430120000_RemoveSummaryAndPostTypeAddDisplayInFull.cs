using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoeBlogs.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSummaryAndPostTypeAddDisplayInFull : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PostType",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "Summary",
                table: "Posts");

            migrationBuilder.AddColumn<bool>(
                name: "DisplayInFull",
                table: "Posts",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DisplayInFull",
                table: "Posts");

            migrationBuilder.AddColumn<string>(
                name: "Summary",
                table: "Posts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PostType",
                table: "Posts",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Long");
        }
    }
}
