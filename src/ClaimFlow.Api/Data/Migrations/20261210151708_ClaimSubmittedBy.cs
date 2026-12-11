using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Api.Data.Migrations;

/// <inheritdoc />
public partial class ClaimSubmittedBy : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "SubmittedBy",
            table: "claims",
            type: "character varying(128)",
            maxLength: 128,
            nullable: false,
            defaultValue: ""
        );

        migrationBuilder.CreateIndex(name: "IX_claims_SubmittedBy", table: "claims", column: "SubmittedBy");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_claims_SubmittedBy", table: "claims");

        migrationBuilder.DropColumn(name: "SubmittedBy", table: "claims");
    }
}
