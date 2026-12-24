using System;
using backend.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261224000000_AddDataIntegrityAndTicketIndexes")]
    public partial class AddDataIntegrityAndTicketIndexes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "users_role_check",
                table: "users",
                sql: "role IN ('Комендант', 'Сантехник', 'Электрик')");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "created_at",
                table: "tickets",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            migrationBuilder.CreateIndex(
                name: "IX_tickets_created_at",
                table: "tickets",
                column: "created_at",
                descending: new[] { true });

            migrationBuilder.CreateIndex(
                name: "IX_tickets_status_created_at",
                table: "tickets",
                columns: new[] { "status", "created_at" },
                descending: new[] { false, true });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_tickets_created_at", table: "tickets");
            migrationBuilder.DropIndex(name: "IX_tickets_status_created_at", table: "tickets");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "created_at",
                table: "tickets",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()");

            migrationBuilder.DropCheckConstraint(name: "users_role_check", table: "users");
        }
    }
}
