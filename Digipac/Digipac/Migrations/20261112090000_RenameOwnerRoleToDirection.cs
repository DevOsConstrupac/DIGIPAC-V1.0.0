using Digipac.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <summary>
    /// Gobernanza de roles (2026-11-12): el rol «Owner» (Dirección) pasa a llamarse «Direction».
    /// Solo datos, sin cambios de esquema (el snapshot no cambia). La bitácora de auditoría conserva el valor
    /// histórico. Las sesiones abiertas con el rol anterior se invalidan solas (Program.cs compara el rol del
    /// token con el de la base) y el usuario vuelve a iniciar sesión.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261112090000_RenameOwnerRoleToDirection")]
    public partial class RenameOwnerRoleToDirection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [AUTHUSERS] SET [Role] = N'Direction' WHERE [Role] = N'Owner';");
            migrationBuilder.Sql("UPDATE [WORKFLOWNOTIFICATIONS] SET [Department] = N'Direction' WHERE [Department] = N'Owner';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [AUTHUSERS] SET [Role] = N'Owner' WHERE [Role] = N'Direction';");
            migrationBuilder.Sql("UPDATE [WORKFLOWNOTIFICATIONS] SET [Department] = N'Owner' WHERE [Department] = N'Direction';");
        }
    }
}
