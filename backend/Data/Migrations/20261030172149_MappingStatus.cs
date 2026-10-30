using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MappingStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "mapping_error",
                table: "repository_contexts",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "mapping_status",
                table: "repository_contexts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "ix_repository_contexts_mapping_status",
                table: "repository_contexts",
                column: "mapping_status");

            // contexto ja preenchido (mapeado ou digitado na tela) entra como Done (2);
            // so os vazios ficam Pending e sao mapeados quando o backend subir
            migrationBuilder.Sql("""
                UPDATE repository_contexts c
                SET mapping_status = 2
                WHERE c.summary IS NOT NULL
                   OR EXISTS (SELECT 1 FROM repository_modules m WHERE m.repository_context_id = c.id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_repository_contexts_mapping_status",
                table: "repository_contexts");

            migrationBuilder.DropColumn(
                name: "mapping_error",
                table: "repository_contexts");

            migrationBuilder.DropColumn(
                name: "mapping_status",
                table: "repository_contexts");
        }
    }
}
