using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CommitTickets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "tickets",
                table: "commits",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            // commits que ja existem: mesma regra do CommitTickets.Extract
            migrationBuilder.Sql(@"
                UPDATE commits c
                SET tickets = s.tickets
                FROM (
                    SELECT m.id, string_agg(DISTINCT n.numero, ', ') AS tickets
                    FROM (
                        SELECT id, (regexp_matches(message, '(?:\mtkt\s*[-#:]?\s*|#)([1-9]\d*(?:/[1-9]\d*)*)\M', 'gi'))[1] AS grupo
                        FROM commits
                    ) m
                    CROSS JOIN LATERAL unnest(string_to_array(m.grupo, '/')) AS n(numero)
                    GROUP BY m.id
                ) s
                WHERE c.id = s.id;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "tickets",
                table: "commits");
        }
    }
}
