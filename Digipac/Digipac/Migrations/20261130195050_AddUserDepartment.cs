using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddUserDepartment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "AUTHUSERS",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AUTHUSERS_DepartmentId",
                table: "AUTHUSERS",
                column: "DepartmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_AUTHUSERS_DEPARTAMENTOS_DepartmentId",
                table: "AUTHUSERS",
                column: "DepartmentId",
                principalTable: "DEPARTAMENTOS",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AUTHUSERS_DEPARTAMENTOS_DepartmentId",
                table: "AUTHUSERS");

            migrationBuilder.DropIndex(
                name: "IX_AUTHUSERS_DepartmentId",
                table: "AUTHUSERS");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "AUTHUSERS");
        }
    }
}
