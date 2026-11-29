using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ReservationService.Migrations;

/// <inheritdoc />
public partial class _20261129183413_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EquipmentType",
            columns: table => new
            {
                ID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EquipmentType", x => x.ID);
            });

        migrationBuilder.CreateTable(
            name: "Laboratory",
            columns: table => new
            {
                ID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Location = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Laboratory", x => x.ID);
            });

        migrationBuilder.CreateTable(
            name: "Equipment",
            columns: table => new
            {
                ID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                InventoryNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                TypeID = table.Column<int>(type: "integer", nullable: false),
                LaboratoryID = table.Column<int>(type: "integer", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Equipment", x => x.ID);
                table.ForeignKey(
                    name: "FK_Equipment_EquipmentType_TypeID",
                    column: x => x.TypeID,
                    principalTable: "EquipmentType",
                    principalColumn: "ID");
                table.ForeignKey(
                    name: "FK_Equipment_Laboratory_LaboratoryID",
                    column: x => x.LaboratoryID,
                    principalTable: "Laboratory",
                    principalColumn: "ID");
            });

        migrationBuilder.CreateTable(
            name: "EquipmentOperatingHours",
            columns: table => new
            {
                ID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                EquipmentID = table.Column<int>(type: "integer", nullable: false),
                DayOfWeek = table.Column<int>(type: "integer", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                IsEnabled = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EquipmentOperatingHours", x => x.ID);
                table.CheckConstraint("CK_EquipmentOperatingHours_Time", "\"StartTime\" < \"EndTime\"");
                table.ForeignKey(
                    name: "FK_EquipmentOperatingHours_Equipment_EquipmentID",
                    column: x => x.EquipmentID,
                    principalTable: "Equipment",
                    principalColumn: "ID");
            });

        migrationBuilder.CreateTable(
            name: "EquipmentUnavailability",
            columns: table => new
            {
                ID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                EquipmentID = table.Column<int>(type: "integer", nullable: false),
                Start = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                End = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                Reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EquipmentUnavailability", x => x.ID);
                table.CheckConstraint("CK_EquipmentUnavailability_Time", "\"Start\" < \"End\"");
                table.ForeignKey(
                    name: "FK_EquipmentUnavailability_Equipment_EquipmentID",
                    column: x => x.EquipmentID,
                    principalTable: "Equipment",
                    principalColumn: "ID");
            });

        migrationBuilder.CreateTable(
            name: "Reservation",
            columns: table => new
            {
                ID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserID = table.Column<int>(type: "integer", nullable: false),
                EquipmentID = table.Column<int>(type: "integer", nullable: false),
                Start = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                End = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                ApprovedBy = table.Column<int>(type: "integer", nullable: true),
                ApprovedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reservation", x => x.ID);
                table.CheckConstraint("CK_Reservation_Time", "\"Start\" < \"End\"");
                table.ForeignKey(
                    name: "FK_Reservation_Equipment_EquipmentID",
                    column: x => x.EquipmentID,
                    principalTable: "Equipment",
                    principalColumn: "ID");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Equipment_InventoryNumber",
            table: "Equipment",
            column: "InventoryNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Equipment_LaboratoryID",
            table: "Equipment",
            column: "LaboratoryID");

        migrationBuilder.CreateIndex(
            name: "IX_Equipment_TypeID",
            table: "Equipment",
            column: "TypeID");

        migrationBuilder.CreateIndex(
            name: "IX_EquipmentOperatingHours_EquipmentID_DayOfWeek",
            table: "EquipmentOperatingHours",
            columns: new[] { "EquipmentID", "DayOfWeek" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_EquipmentType_Name",
            table: "EquipmentType",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_EquipmentUnavailability_EquipmentID",
            table: "EquipmentUnavailability",
            column: "EquipmentID");

        migrationBuilder.CreateIndex(
            name: "IX_Reservation_EquipmentID",
            table: "Reservation",
            column: "EquipmentID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EquipmentOperatingHours");

        migrationBuilder.DropTable(
            name: "EquipmentUnavailability");

        migrationBuilder.DropTable(
            name: "Reservation");

        migrationBuilder.DropTable(
            name: "Equipment");

        migrationBuilder.DropTable(
            name: "EquipmentType");

        migrationBuilder.DropTable(
            name: "Laboratory");
    }
}
