using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniProject.Migrations
{
    /// <inheritdoc />
    public partial class AddReporterToComment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "MemberUserId",
                table: "Comments",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "ReporterUserId",
                table: "Comments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Comments_ReporterUserId",
                table: "Comments",
                column: "ReporterUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Comments_Users_ReporterUserId",
                table: "Comments",
                column: "ReporterUserId",
                principalTable: "Users",
                principalColumn: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Comments_Users_ReporterUserId",
                table: "Comments");

            migrationBuilder.DropIndex(
                name: "IX_Comments_ReporterUserId",
                table: "Comments");

            migrationBuilder.DropColumn(
                name: "ReporterUserId",
                table: "Comments");

            migrationBuilder.AlterColumn<int>(
                name: "MemberUserId",
                table: "Comments",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
