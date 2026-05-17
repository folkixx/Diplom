using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Diplom.Repositories.Migrations
{
    public partial class AddTaskIsCompleted : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCompleted",
                table: "ProjectTasks",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsCompleted",
                table: "ProjectTasks");
        }
    }
}
