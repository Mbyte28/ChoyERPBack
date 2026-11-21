namespace ChoyERP.Application.Common.Security;

public static class RoleNames
{
    public const string Administrator = "Administrador";
    public const string Commercial = "Comercial";
    public const string Engineering = "Ingeniería";
    public const string Warehouse = "Almacenero";
    public const string Technician = "Técnico";
}

/// <summary>
/// Roles iniciales propuestos en la especificación. Se siembran al crear la base de datos.
/// </summary>
public static class RoleCatalog
{
    public static IReadOnlyList<RoleDefinition> All { get; } =
    [
        new(
            RoleNames.Administrator,
            "Acceso total a todos los módulos y a la gestión de usuarios.",
            Permissions.All.Select(p => p.Code).ToArray()),
        new(
            RoleNames.Commercial,
            "Contrataciones y venta de equipos.",
            [
                Permissions.Clients.Read,
                Permissions.Clients.Create,
                Permissions.Clients.Update,
                Permissions.ProjectRequests.Read,
                Permissions.ProjectRequests.Create,
                Permissions.ProjectRequests.Update,
                Permissions.ProjectRequests.Cancel,
                Permissions.Quotes.Read,
                Permissions.Quotes.Create,
                Permissions.Quotes.Update,
                Permissions.Quotes.Send,
                Permissions.Quotes.Decide,
                Permissions.Contracts.Read,
                Permissions.Contracts.Create,
                Permissions.Contracts.Update,
                Permissions.Projects.Read,
                Permissions.Projects.Create,
                Permissions.Engineering.Read,
                Permissions.TechnicalDocuments.Read,
                Permissions.Inventory.Read,
                Permissions.Sales.Read,
                Permissions.Sales.Create,
                Permissions.Sales.Update,
                Permissions.Sales.Confirm,
                Permissions.Sales.Complete,
                Permissions.Sales.Cancel,
                Permissions.Installations.Read,
                Permissions.Installations.Create,
                Permissions.Installations.Update,
                Permissions.Equipment.Read,
                Permissions.Equipment.Create,
                Permissions.Equipment.Update,
                Permissions.Visits.Read,
                Permissions.Maintenance.Read,
                Permissions.WorkOrders.Read,
            ]),
        new(
            RoleNames.Engineering,
            "Sistemas de refrigeración y documentación técnica.",
            [
                Permissions.Clients.Read,
                Permissions.Workers.Read,
                Permissions.ProjectRequests.Read,
                Permissions.Quotes.Read,
                Permissions.Contracts.Read,
                Permissions.Projects.Read,
                Permissions.Projects.Update,
                Permissions.Engineering.Read,
                Permissions.Engineering.Create,
                Permissions.Engineering.Update,
                Permissions.Engineering.Approve,
                Permissions.TechnicalDocuments.Read,
                Permissions.TechnicalDocuments.Create,
                Permissions.TechnicalDocuments.Update,
                Permissions.TechnicalDocuments.Approve,
                Permissions.Inventory.Read,
                Permissions.Sales.Read,
                Permissions.Installations.Read,
                Permissions.Equipment.Read,
                Permissions.Equipment.Update,
                Permissions.Equipment.ChangeStatus,
                Permissions.Visits.Read,
                Permissions.Visits.Create,
                Permissions.Visits.Update,
                Permissions.Visits.Complete,
                Permissions.Maintenance.Read,
                Permissions.Maintenance.Create,
                Permissions.Maintenance.Update,
                Permissions.Maintenance.Deactivate,
                Permissions.WorkOrders.Read,
                Permissions.WorkOrders.Create,
                Permissions.WorkOrders.Update,
                Permissions.WorkOrders.Schedule,
            ]),
        new(
            RoleNames.Warehouse,
            "Almacén y movimientos de inventario.",
            [
                Permissions.Clients.Read,
                Permissions.Projects.Read,
                Permissions.Inventory.Read,
                Permissions.Inventory.Create,
                Permissions.Inventory.Update,
                Permissions.Inventory.Deactivate,
                Permissions.Inventory.Move,
                Permissions.Sales.Read,
                Permissions.Sales.Deliver,
                Permissions.Installations.Read,
                Permissions.Equipment.Read,
                Permissions.WorkOrders.Read,
            ]),
        new(
            RoleNames.Technician,
            "Seguimiento de equipos, inspecciones y mantenimiento.",
            [
                Permissions.Clients.Read,
                Permissions.Workers.Read,
                Permissions.Projects.Read,
                Permissions.Engineering.Read,
                Permissions.TechnicalDocuments.Read,
                Permissions.Inventory.Read,
                Permissions.Sales.Read,
                Permissions.Installations.Read,
                Permissions.Installations.Update,
                Permissions.Installations.Complete,
                Permissions.Equipment.Read,
                Permissions.Equipment.Update,
                Permissions.Equipment.ChangeStatus,
                Permissions.Visits.Read,
                Permissions.Visits.Create,
                Permissions.Visits.Update,
                Permissions.Visits.Complete,
                Permissions.Visits.Cancel,
                Permissions.Maintenance.Read,
                Permissions.WorkOrders.Read,
                Permissions.WorkOrders.Create,
                Permissions.WorkOrders.Update,
                Permissions.WorkOrders.Schedule,
                Permissions.WorkOrders.Start,
                Permissions.WorkOrders.Complete,
                Permissions.WorkOrders.Cancel,
                Permissions.WorkOrders.Parts,
            ]),
    ];
}

public sealed record RoleDefinition(
    string Name,
    string Description,
    IReadOnlyList<string> PermissionCodes,
    bool IsSystemRole = true);
