using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Api.Data.Migrations;

/// <inheritdoc />
public partial class AddPolicies : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "poicies",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PolicyNumber = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                HolderName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                ProductLine = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Deductible = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                CoverageLimit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                EndDate = table.Column<DateOnly>(type: "date", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_poicies", x => x.Id);
                table.UniqueConstraint("AK_poicies_PolicyNumber", x => x.PolicyNumber);
                table.CheckConstraint("ck_policies_dates", "\"EndDate\" >= \"StartDate\"");
                table.CheckConstraint("ck_policies_money", "\"Deductible\" >= 0 AND \"CoverageLimit\" > 0");
            });

        migrationBuilder.AddForeignKey(
            name: "FK_claims_poicies_PolicyNumber",
            table: "claims",
            column: "PolicyNumber",
            principalTable: "poicies",
            principalColumn: "PolicyNumber",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_claims_poicies_PolicyNumber",
            table: "claims");

        migrationBuilder.DropTable(
            name: "poicies");
    }
}
