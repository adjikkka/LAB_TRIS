using Microsoft.EntityFrameworkCore.Migrations;
using backend.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace backend.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261223000000_AddCompletionComment")]
public partial class AddCompletionComment : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "completion_comment",
            table: "tickets",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "completion_comment", table: "tickets");
    }
}
