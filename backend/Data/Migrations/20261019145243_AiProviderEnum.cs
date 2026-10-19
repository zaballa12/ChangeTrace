using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AiProviderEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // o Postgres nao converte texto em inteiro sozinho: precisa do USING
            // o default antigo e texto e impede a conversao: remove antes de trocar o tipo
            migrationBuilder.Sql("""
                ALTER TABLE "RepositorySettings" ALTER COLUMN "AiProvider" DROP DEFAULT;
                ALTER TABLE "RepositorySettings"
                ALTER COLUMN "AiProvider" TYPE integer
                USING CASE "AiProvider" WHEN 'claude-cli' THEN 0 ELSE 0 END;
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "CommitAnalyses" ALTER COLUMN "Provider" DROP DEFAULT;
                ALTER TABLE "CommitAnalyses"
                ALTER COLUMN "Provider" TYPE integer
                USING CASE "Provider" WHEN 'claude-cli' THEN 0 ELSE 0 END;
                """);

            migrationBuilder.UpdateData(
                table: "RepositorySettings",
                keyColumn: "Id",
                keyValue: 1,
                column: "AiProvider",
                value: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "AiProvider",
                table: "RepositorySettings",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Provider",
                table: "CommitAnalyses",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.UpdateData(
                table: "RepositorySettings",
                keyColumn: "Id",
                keyValue: 1,
                column: "AiProvider",
                value: "claude-cli");
        }
    }
}
