using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RS1_2024_25.API.Migrations
{
    /// <inheritdoc />
    public partial class AddMaidaAdminAndUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                table: "User",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<int>(
                name: "GenderID",
                table: "User",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CityID",
                table: "User",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.InsertData(
                table: "Account",
                columns: new[] { "AccountID", "Email", "FirstName", "LastName", "Password", "ResetToken", "ResetTokenExpiry", "Username" },
                values: new object[,]
                {
                    { 15, "maidakvc@gmail.com", "Maida", "Kovac", "MaidaPass", null, null, "MaidaAdmin" },
                    { 16, "maidakvc@gmail.com", "Maida", "Kovac", "MaidaPass", null, null, "MaidaUser" }
                });

            migrationBuilder.UpdateData(
                table: "Owner",
                keyColumn: "AccountID",
                keyValue: 9,
                column: "CreatedAt",
                value: new DateTime(2026, 1, 16, 16, 15, 39, 828, DateTimeKind.Utc));

            migrationBuilder.UpdateData(
                table: "Owner",
                keyColumn: "AccountID",
                keyValue: 10,
                column: "CreatedAt",
                value: new DateTime(2026, 1, 16, 16, 15, 39, 828, DateTimeKind.Utc).AddTicks(80));

            migrationBuilder.UpdateData(
                table: "Owner",
                keyColumn: "AccountID",
                keyValue: 11,
                column: "CreatedAt",
                value: new DateTime(2026, 1, 16, 16, 15, 39, 828, DateTimeKind.Utc).AddTicks(80));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 5,
                column: "CreatedAt",
                value: new DateTime(2026, 1, 16, 16, 15, 39, 827, DateTimeKind.Utc).AddTicks(9550));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 6,
                column: "CreatedAt",
                value: new DateTime(2026, 1, 16, 16, 15, 39, 827, DateTimeKind.Utc).AddTicks(9630));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 7,
                column: "CreatedAt",
                value: new DateTime(2026, 1, 16, 16, 15, 39, 827, DateTimeKind.Utc).AddTicks(9640));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 8,
                column: "CreatedAt",
                value: new DateTime(2026, 1, 16, 16, 15, 39, 827, DateTimeKind.Utc).AddTicks(9640));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 12,
                column: "CreatedAt",
                value: new DateTime(2026, 1, 16, 16, 15, 39, 827, DateTimeKind.Utc).AddTicks(9640));

            migrationBuilder.InsertData(
                table: "Administrator",
                columns: new[] { "AccountID", "Image" },
                values: new object[] { 15, null });

            migrationBuilder.InsertData(
                table: "User",
                columns: new[] { "AccountID", "CityID", "CreatedAt", "GenderID", "Phone" },
                values: new object[] { 16, 1, new DateTime(2026, 1, 16, 16, 15, 39, 827, DateTimeKind.Utc).AddTicks(9640), 2, "+38761000333" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Administrator",
                keyColumn: "AccountID",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "Account",
                keyColumn: "AccountID",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "Account",
                keyColumn: "AccountID",
                keyValue: 16);

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                table: "User",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "GenderID",
                table: "User",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CityID",
                table: "User",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "Owner",
                keyColumn: "AccountID",
                keyValue: 9,
                column: "CreatedAt",
                value: new DateTime(2025, 5, 7, 15, 27, 5, 56, DateTimeKind.Utc).AddTicks(3484));

            migrationBuilder.UpdateData(
                table: "Owner",
                keyColumn: "AccountID",
                keyValue: 10,
                column: "CreatedAt",
                value: new DateTime(2025, 5, 7, 15, 27, 5, 56, DateTimeKind.Utc).AddTicks(3607));

            migrationBuilder.UpdateData(
                table: "Owner",
                keyColumn: "AccountID",
                keyValue: 11,
                column: "CreatedAt",
                value: new DateTime(2025, 5, 7, 15, 27, 5, 56, DateTimeKind.Utc).AddTicks(3609));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 5,
                column: "CreatedAt",
                value: new DateTime(2025, 5, 7, 15, 27, 5, 56, DateTimeKind.Utc).AddTicks(2604));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 6,
                column: "CreatedAt",
                value: new DateTime(2025, 5, 7, 15, 27, 5, 56, DateTimeKind.Utc).AddTicks(2779));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 7,
                column: "CreatedAt",
                value: new DateTime(2025, 5, 7, 15, 27, 5, 56, DateTimeKind.Utc).AddTicks(2794));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 8,
                column: "CreatedAt",
                value: new DateTime(2025, 5, 7, 15, 27, 5, 56, DateTimeKind.Utc).AddTicks(2796));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "AccountID",
                keyValue: 12,
                column: "CreatedAt",
                value: new DateTime(2025, 5, 7, 15, 27, 5, 56, DateTimeKind.Utc).AddTicks(2798));
        }
    }
}
