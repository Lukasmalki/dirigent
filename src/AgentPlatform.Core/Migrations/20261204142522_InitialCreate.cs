using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentPlatform.Core.Migrations;

/// <inheritdoc />
public partial class _20261204142522_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Agents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Instructions = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Model = table.Column<string>(type: "nvarchar(max)", nullable: false),
                MaxSteps = table.Column<int>(type: "int", nullable: false),
                ToolNames = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Agents", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Runs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Goal = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                InputTokens = table.Column<int>(type: "int", nullable: false),
                OutputTokens = table.Column<int>(type: "int", nullable: false),
                CostUsd = table.Column<decimal>(type: "decimal(18,8)", precision: 18, scale: 8, nullable: false),
                Error = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Runs", x => x.Id);
                table.ForeignKey(
                    name: "FK_Runs_Agents_AgentId",
                    column: x => x.AgentId,
                    principalTable: "Agents",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RunSteps",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Number = table.Column<int>(type: "int", nullable: false),
                AssistantText = table.Column<string>(type: "nvarchar(max)", nullable: true),
                StopReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                InputTokens = table.Column<int>(type: "int", nullable: false),
                OutputTokens = table.Column<int>(type: "int", nullable: false),
                DurationMs = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RunSteps", x => x.Id);
                table.ForeignKey(
                    name: "FK_RunSteps_Runs_RunId",
                    column: x => x.RunId,
                    principalTable: "Runs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ToolCalls",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RunStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ToolName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                InputJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OutputText = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IsError = table.Column<bool>(type: "bit", nullable: false),
                DurationMs = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ToolCalls", x => x.Id);
                table.ForeignKey(
                    name: "FK_ToolCalls_RunSteps_RunStepId",
                    column: x => x.RunStepId,
                    principalTable: "RunSteps",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Agents_Name",
            table: "Agents",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Runs_AgentId",
            table: "Runs",
            column: "AgentId");

        migrationBuilder.CreateIndex(
            name: "IX_Runs_Status_CreatedAt",
            table: "Runs",
            columns: new[] { "Status", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_RunSteps_RunId_Number",
            table: "RunSteps",
            columns: new[] { "RunId", "Number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ToolCalls_RunStepId",
            table: "ToolCalls",
            column: "RunStepId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ToolCalls");

        migrationBuilder.DropTable(
            name: "RunSteps");

        migrationBuilder.DropTable(
            name: "Runs");

        migrationBuilder.DropTable(
            name: "Agents");
    }
}
