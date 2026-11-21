using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChoyERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEngineeringModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "refrigeration_systems",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    client_id = table.Column<Guid>(type: "uuid", nullable: false),
                    installation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    location = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    design_temperature_c = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    operating_temperature_min_c = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    operating_temperature_max_c = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    capacity_kw = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    refrigerant_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    specifications = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    responsible_worker_id = table.Column<Guid>(type: "uuid", nullable: true),
                    design_date = table.Column<DateOnly>(type: "date", nullable: false),
                    approved_date = table.Column<DateOnly>(type: "date", nullable: true),
                    installed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_refrigeration_systems", x => x.id);
                    table.CheckConstraint("ck_refrigeration_systems_capacity", "capacity_kw IS NULL OR capacity_kw > 0");
                    table.CheckConstraint("ck_refrigeration_systems_temperatures", "operating_temperature_min_c IS NULL OR operating_temperature_max_c IS NULL OR operating_temperature_min_c <= operating_temperature_max_c");
                    table.ForeignKey(
                        name: "fk_refrigeration_systems_clients_client_id",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_refrigeration_systems_installations_installation_id",
                        column: x => x.installation_id,
                        principalTable: "installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_refrigeration_systems_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_refrigeration_systems_workers_responsible_worker_id",
                        column: x => x.responsible_worker_id,
                        principalTable: "workers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "system_components",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    system_id = table.Column<Guid>(type: "uuid", nullable: false),
                    inventory_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    brand = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    serial_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    capacity = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    specifications = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_system_components", x => x.id);
                    table.CheckConstraint("ck_system_components_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_system_components_inventory_items_inventory_item_id",
                        column: x => x.inventory_item_id,
                        principalTable: "inventory_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_system_components_refrigeration_systems_system_id",
                        column: x => x.system_id,
                        principalTable: "refrigeration_systems",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "technical_documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: true),
                    installation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    system_id = table.Column<Guid>(type: "uuid", nullable: true),
                    file_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    file_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    content_type = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    file_size_bytes = table.Column<long>(type: "bigint", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false),
                    issued_by_worker_id = table.Column<Guid>(type: "uuid", nullable: true),
                    issued_date = table.Column<DateOnly>(type: "date", nullable: false),
                    approved_by_worker_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_date = table.Column<DateOnly>(type: "date", nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_technical_documents", x => x.id);
                    table.CheckConstraint("ck_technical_documents_approval", "status <> 'Approved' OR (approved_by_worker_id IS NOT NULL AND approved_date IS NOT NULL)");
                    table.CheckConstraint("ck_technical_documents_file_size", "file_size_bytes IS NULL OR file_size_bytes >= 0");
                    table.CheckConstraint("ck_technical_documents_target", "project_id IS NOT NULL OR installation_id IS NOT NULL OR system_id IS NOT NULL");
                    table.CheckConstraint("ck_technical_documents_version", "version > 0");
                    table.ForeignKey(
                        name: "fk_technical_documents_installations_installation_id",
                        column: x => x.installation_id,
                        principalTable: "installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_technical_documents_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_technical_documents_refrigeration_systems_system_id",
                        column: x => x.system_id,
                        principalTable: "refrigeration_systems",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_technical_documents_workers_approved_by_worker_id",
                        column: x => x.approved_by_worker_id,
                        principalTable: "workers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_technical_documents_workers_issued_by_worker_id",
                        column: x => x.issued_by_worker_id,
                        principalTable: "workers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_refrigeration_systems_client_id",
                table: "refrigeration_systems",
                column: "client_id");

            migrationBuilder.CreateIndex(
                name: "ix_refrigeration_systems_code",
                table: "refrigeration_systems",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_refrigeration_systems_design_date",
                table: "refrigeration_systems",
                column: "design_date");

            migrationBuilder.CreateIndex(
                name: "ix_refrigeration_systems_installation_id",
                table: "refrigeration_systems",
                column: "installation_id");

            migrationBuilder.CreateIndex(
                name: "ix_refrigeration_systems_project_id",
                table: "refrigeration_systems",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "ix_refrigeration_systems_responsible_worker_id",
                table: "refrigeration_systems",
                column: "responsible_worker_id");

            migrationBuilder.CreateIndex(
                name: "ix_refrigeration_systems_status",
                table: "refrigeration_systems",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_refrigeration_systems_type",
                table: "refrigeration_systems",
                column: "type");

            migrationBuilder.CreateIndex(
                name: "ix_system_components_inventory_item_id",
                table: "system_components",
                column: "inventory_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_system_components_system_id",
                table: "system_components",
                column: "system_id");

            migrationBuilder.CreateIndex(
                name: "ix_system_components_type",
                table: "system_components",
                column: "type");

            migrationBuilder.CreateIndex(
                name: "ix_technical_documents_approved_by_worker_id",
                table: "technical_documents",
                column: "approved_by_worker_id");

            migrationBuilder.CreateIndex(
                name: "ix_technical_documents_code",
                table: "technical_documents",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_technical_documents_installation_id",
                table: "technical_documents",
                column: "installation_id");

            migrationBuilder.CreateIndex(
                name: "ix_technical_documents_issued_by_worker_id",
                table: "technical_documents",
                column: "issued_by_worker_id");

            migrationBuilder.CreateIndex(
                name: "ix_technical_documents_issued_date",
                table: "technical_documents",
                column: "issued_date");

            migrationBuilder.CreateIndex(
                name: "ix_technical_documents_project_id",
                table: "technical_documents",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "ix_technical_documents_status",
                table: "technical_documents",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_technical_documents_system_id",
                table: "technical_documents",
                column: "system_id");

            migrationBuilder.CreateIndex(
                name: "ix_technical_documents_type",
                table: "technical_documents",
                column: "type");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "system_components");

            migrationBuilder.DropTable(
                name: "technical_documents");

            migrationBuilder.DropTable(
                name: "refrigeration_systems");
        }
    }
}
