using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentPlatform.Core.Migrations;

/// <inheritdoc />
public partial class _20261208223818_AddQueueAndResume : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Index",
            table: "ToolCalls",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "ToolUseId",
            table: "ToolCalls",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "RawContentJson",
            table: "RunSteps",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Attempts",
            table: "Runs",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LeaseExpiresAt",
            table: "Runs",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "WorkerId",
            table: "Runs",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Runs_Status_LeaseExpiresAt",
            table: "Runs",
            columns: new[] { "Status", "LeaseExpiresAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Runs_Status_LeaseExpiresAt",
            table: "Runs");

        migrationBuilder.DropColumn(
            name: "Index",
            table: "ToolCalls");

        migrationBuilder.DropColumn(
            name: "ToolUseId",
            table: "ToolCalls");

        migrationBuilder.DropColumn(
            name: "RawContentJson",
            table: "RunSteps");

        migrationBuilder.DropColumn(
            name: "Attempts",
            table: "Runs");

        migrationBuilder.DropColumn(
            name: "LeaseExpiresAt",
            table: "Runs");

        migrationBuilder.DropColumn(
            name: "WorkerId",
            table: "Runs");
    }
}
