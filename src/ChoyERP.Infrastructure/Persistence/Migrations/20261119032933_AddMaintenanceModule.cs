using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChoyERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMaintenanceModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "work_order_id",
                table: "inventory_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "maintenance_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    client_id = table.Column<Guid>(type: "uuid", nullable: false),
                    installation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    equipment_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    frequency = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    interval_days = table.Column<int>(type: "integer", nullable: true),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    next_due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    responsible_worker_id = table.Column<Guid>(type: "uuid", nullable: false),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_maintenance_plans", x => x.id);
                    table.CheckConstraint("ck_maintenance_plans_dates", "next_due_date >= start_date AND (end_date IS NULL OR end_date >= start_date)");
                    table.CheckConstraint("ck_maintenance_plans_interval", "frequency <> 'Custom' OR (interval_days IS NOT NULL AND interval_days > 0)");
                    table.ForeignKey(
                        name: "fk_maintenance_plans_clients_client_id",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_maintenance_plans_installations_installation_id",
                        column: x => x.installation_id,
                        principalTable: "installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_maintenance_plans_installed_equipment_equipment_id",
                        column: x => x.equipment_id,
                        principalTable: "installed_equipment",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_maintenance_plans_workers_responsible_worker_id",
                        column: x => x.responsible_worker_id,
                        principalTable: "workers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "technical_visits",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    client_id = table.Column<Guid>(type: "uuid", nullable: false),
                    installation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purpose = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    scheduled_date = table.Column<DateOnly>(type: "date", nullable: true),
                    visit_date = table.Column<DateOnly>(type: "date", nullable: true),
                    responsible_worker_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    result = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: true),
                    cancellation_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_technical_visits", x => x.id);
                    table.CheckConstraint("ck_technical_visits_cancellation", "status <> 'Cancelled' OR cancellation_reason IS NOT NULL");
                    table.CheckConstraint("ck_technical_visits_completion", "status <> 'Completed' OR (visit_date IS NOT NULL AND result IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_technical_visits_clients_client_id",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_technical_visits_installations_installation_id",
                        column: x => x.installation_id,
                        principalTable: "installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_technical_visits_workers_responsible_worker_id",
                        column: x => x.responsible_worker_id,
                        principalTable: "workers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "work_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    client_id = table.Column<Guid>(type: "uuid", nullable: false),
                    installation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    equipment_id = table.Column<Guid>(type: "uuid", nullable: true),
                    maintenance_plan_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reported_date = table.Column<DateOnly>(type: "date", nullable: false),
                    scheduled_date = table.Column<DateOnly>(type: "date", nullable: true),
                    started_date = table.Column<DateOnly>(type: "date", nullable: true),
                    completed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    assigned_worker_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    diagnosis = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    solution = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    activities = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    cancellation_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_work_orders", x => x.id);
                    table.CheckConstraint("ck_work_orders_cancellation", "status <> 'Cancelled' OR cancellation_reason IS NOT NULL");
                    table.CheckConstraint("ck_work_orders_completion", "status <> 'Completed' OR (completed_date IS NOT NULL AND diagnosis IS NOT NULL AND activities IS NOT NULL)");
                    table.CheckConstraint("ck_work_orders_dates", "(scheduled_date IS NULL OR scheduled_date >= reported_date) AND (started_date IS NULL OR started_date >= reported_date) AND (completed_date IS NULL OR started_date IS NULL OR completed_date >= started_date)");
                    table.ForeignKey(
                        name: "fk_work_orders_clients_client_id",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_orders_installations_installation_id",
                        column: x => x.installation_id,
                        principalTable: "installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_orders_installed_equipment_equipment_id",
                        column: x => x.equipment_id,
                        principalTable: "installed_equipment",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_orders_maintenance_plans_maintenance_plan_id",
                        column: x => x.maintenance_plan_id,
                        principalTable: "maintenance_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_orders_workers_assigned_worker_id",
                        column: x => x.assigned_worker_id,
                        principalTable: "workers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "equipment_inspections",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    equipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    result = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    observations = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_equipment_inspections", x => x.id);
                    table.ForeignKey(
                        name: "fk_equipment_inspections_installed_equipment_equipment_id",
                        column: x => x.equipment_id,
                        principalTable: "installed_equipment",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_equipment_inspections_technical_visits_visit_id",
                        column: x => x.visit_id,
                        principalTable: "technical_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "work_order_parts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    work_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    inventory_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_work_order_parts", x => x.id);
                    table.CheckConstraint("ck_work_order_parts_quantity", "quantity > 0");
                    table.CheckConstraint("ck_work_order_parts_unit_cost", "unit_cost >= 0");
                    table.ForeignKey(
                        name: "fk_work_order_parts_inventory_items_inventory_item_id",
                        column: x => x.inventory_item_id,
                        principalTable: "inventory_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_order_parts_work_orders_work_order_id",
                        column: x => x.work_order_id,
                        principalTable: "work_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "inspection_measurements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    inspection_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inspection_measurements", x => x.id);
                    table.ForeignKey(
                        name: "fk_inspection_measurements_equipment_inspections_inspection_id",
                        column: x => x.inspection_id,
                        principalTable: "equipment_inspections",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_inventory_movements_work_order_id",
                table: "inventory_movements",
                column: "work_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_equipment_inspections_equipment_id",
                table: "equipment_inspections",
                column: "equipment_id");

            migrationBuilder.CreateIndex(
                name: "ix_equipment_inspections_result",
                table: "equipment_inspections",
                column: "result");

            migrationBuilder.CreateIndex(
                name: "ix_equipment_inspections_visit_id",
                table: "equipment_inspections",
                column: "visit_id");

            migrationBuilder.CreateIndex(
                name: "ix_equipment_inspections_visit_id_equipment_id",
                table: "equipment_inspections",
                columns: new[] { "visit_id", "equipment_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_inspection_measurements_inspection_id",
                table: "inspection_measurements",
                column: "inspection_id");

            migrationBuilder.CreateIndex(
                name: "ix_maintenance_plans_client_id",
                table: "maintenance_plans",
                column: "client_id");

            migrationBuilder.CreateIndex(
                name: "ix_maintenance_plans_code",
                table: "maintenance_plans",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_maintenance_plans_equipment_id",
                table: "maintenance_plans",
                column: "equipment_id");

            migrationBuilder.CreateIndex(
                name: "ix_maintenance_plans_installation_id",
                table: "maintenance_plans",
                column: "installation_id");

            migrationBuilder.CreateIndex(
                name: "ix_maintenance_plans_is_active",
                table: "maintenance_plans",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_maintenance_plans_is_active_next_due_date",
                table: "maintenance_plans",
                columns: new[] { "is_active", "next_due_date" });

            migrationBuilder.CreateIndex(
                name: "ix_maintenance_plans_next_due_date",
                table: "maintenance_plans",
                column: "next_due_date");

            migrationBuilder.CreateIndex(
                name: "ix_maintenance_plans_responsible_worker_id",
                table: "maintenance_plans",
                column: "responsible_worker_id");

            migrationBuilder.CreateIndex(
                name: "ix_technical_visits_client_id",
                table: "technical_visits",
                column: "client_id");

            migrationBuilder.CreateIndex(
                name: "ix_technical_visits_code",
                table: "technical_visits",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_technical_visits_installation_id",
                table: "technical_visits",
                column: "installation_id");

            migrationBuilder.CreateIndex(
                name: "ix_technical_visits_purpose",
                table: "technical_visits",
                column: "purpose");

            migrationBuilder.CreateIndex(
                name: "ix_technical_visits_responsible_worker_id",
                table: "technical_visits",
                column: "responsible_worker_id");

            migrationBuilder.CreateIndex(
                name: "ix_technical_visits_scheduled_date",
                table: "technical_visits",
                column: "scheduled_date");

            migrationBuilder.CreateIndex(
                name: "ix_technical_visits_status",
                table: "technical_visits",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_work_order_parts_inventory_item_id",
                table: "work_order_parts",
                column: "inventory_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_work_order_parts_work_order_id",
                table: "work_order_parts",
                column: "work_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_work_order_parts_work_order_id_inventory_item_id",
                table: "work_order_parts",
                columns: new[] { "work_order_id", "inventory_item_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_assigned_worker_id",
                table: "work_orders",
                column: "assigned_worker_id");

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_client_id",
                table: "work_orders",
                column: "client_id");

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_code",
                table: "work_orders",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_completed_date",
                table: "work_orders",
                column: "completed_date");

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_equipment_id",
                table: "work_orders",
                column: "equipment_id");

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_installation_id",
                table: "work_orders",
                column: "installation_id");

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_maintenance_plan_id",
                table: "work_orders",
                column: "maintenance_plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_priority",
                table: "work_orders",
                column: "priority");

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_reported_date",
                table: "work_orders",
                column: "reported_date");

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_scheduled_date",
                table: "work_orders",
                column: "scheduled_date");

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_status",
                table: "work_orders",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_type",
                table: "work_orders",
                column: "type");

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_movements_work_orders_work_order_id",
                table: "inventory_movements",
                column: "work_order_id",
                principalTable: "work_orders",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_inventory_movements_work_orders_work_order_id",
                table: "inventory_movements");

            migrationBuilder.DropTable(
                name: "inspection_measurements");

            migrationBuilder.DropTable(
                name: "work_order_parts");

            migrationBuilder.DropTable(
                name: "equipment_inspections");

            migrationBuilder.DropTable(
                name: "work_orders");

            migrationBuilder.DropTable(
                name: "technical_visits");

            migrationBuilder.DropTable(
                name: "maintenance_plans");

            migrationBuilder.DropIndex(
                name: "ix_inventory_movements_work_order_id",
                table: "inventory_movements");

            migrationBuilder.DropColumn(
                name: "work_order_id",
                table: "inventory_movements");
        }
    }
}
