using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Server.Migrations
{
    /// <inheritdoc />
    public partial class AddInsuranceToPatientTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "InsuranceCompanyId",
                table: "Patients",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Patients_InsuranceCompanyId",
                table: "Patients",
                column: "InsuranceCompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Patients_InsuranceCompanies_InsuranceCompanyId",
                table: "Patients",
                column: "InsuranceCompanyId",
                principalTable: "InsuranceCompanies",
                principalColumn: "InsuranceCompanyId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Patients_InsuranceCompanies_InsuranceCompanyId",
                table: "Patients");

            migrationBuilder.DropIndex(
                name: "IX_Patients_InsuranceCompanyId",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "InsuranceCompanyId",
                table: "Patients");
        }
    }
}
