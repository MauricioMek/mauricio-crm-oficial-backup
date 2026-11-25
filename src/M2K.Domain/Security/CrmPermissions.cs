namespace M2K.Domain.Security;

/// <summary>
/// Central catalog of CRM module permissions for fine-grained authorization.
/// Designed to integrate seamlessly with Foundation's PermissionSet and RequirePermissionAttribute.
/// </summary>
public static class CrmPermissions
{
    public const string Module = "crm";
    public const string All = "crm.*";

    public static class Leads
    {
        public const string All = "crm.leads.*";
        public const string Read = "crm.leads.read";
        public const string Create = "crm.leads.create";
        public const string Update = "crm.leads.update";
        public const string Delete = "crm.leads.delete";
    }

    public static class Contacts
    {
        public const string All = "crm.contacts.*";
        public const string Read = "crm.contacts.read";
        public const string Create = "crm.contacts.create";
        public const string Update = "crm.contacts.update";
        public const string Delete = "crm.contacts.delete";
    }

    public static class Organizations
    {
        public const string All = "crm.organizations.*";
        public const string Read = "crm.organizations.read";
        public const string Create = "crm.organizations.create";
        public const string Update = "crm.organizations.update";
        public const string Delete = "crm.organizations.delete";
    }

    // Alias for Organizations to ensure backward compatibility with scaffolding
    public static class Companies
    {
        public const string All = "crm.companies.*";
        public const string Read = "crm.companies.read";
        public const string Create = "crm.companies.create";
        public const string Update = "crm.companies.update";
        public const string Delete = "crm.companies.delete";
    }

    public static class Pipeline
    {
        public const string All = "crm.pipeline.*";
        public const string Read = "crm.pipeline.read";
        public const string Manage = "crm.pipeline.manage";
    }

    public static class Opportunities
    {
        public const string All = "crm.opportunities.*";
        public const string Read = "crm.opportunities.read";
        public const string Create = "crm.opportunities.create";
        public const string Update = "crm.opportunities.update";
        public const string Delete = "crm.opportunities.delete";
    }

    public static class Activities
    {
        public const string All = "crm.activities.*";
        public const string Read = "crm.activities.read";
        public const string Create = "crm.activities.create";
        public const string Update = "crm.activities.update";
        public const string Delete = "crm.activities.delete";
    }

    public static class Tasks
    {
        public const string All = "crm.tasks.*";
        public const string Read = "crm.tasks.read";
        public const string Create = "crm.tasks.create";
        public const string Update = "crm.tasks.update";
        public const string Delete = "crm.tasks.delete";
    }

    public static class Calendar
    {
        public const string All = "crm.calendar.*";
        public const string Read = "crm.calendar.read";
        public const string Create = "crm.calendar.create";
        public const string Update = "crm.calendar.update";
        public const string Delete = "crm.calendar.delete";
    }

    public static class Forms
    {
        public const string All = "crm.forms.*";
        public const string Read = "crm.forms.read";
        public const string Create = "crm.forms.create";
        public const string Update = "crm.forms.update";
        public const string Delete = "crm.forms.delete";
    }

    public static class Products
    {
        public const string All = "crm.products.*";
        public const string Read = "crm.products.read";
        public const string Create = "crm.products.create";
        public const string Update = "crm.products.update";
        public const string Delete = "crm.products.delete";
    }

    public static class Files
    {
        public const string All = "crm.files.*";
        public const string Read = "crm.files.read";
        public const string Upload = "crm.files.upload";
        public const string Delete = "crm.files.delete";
    }

    public static class CustomFields
    {
        public const string All = "crm.customfields.*";
        public const string Read = "crm.customfields.read";
        public const string Manage = "crm.customfields.manage";
    }

    public static class Team
    {
        public const string All = "crm.team.*";
        public const string Read = "crm.team.read";
        public const string Manage = "crm.team.manage";
    }

    public static class Communication
    {
        public const string All = "crm.communication.*";
        public const string Read = "crm.communication.read";
        public const string Write = "crm.communication.write";
        public const string Templates = "crm.communication.templates";
    }

    public static class Integrations
    {
        public const string All = "crm.integrations.*";
        public const string Read = "crm.integrations.read";
        public const string Manage = "crm.integrations.manage";
    }

    public static class Automation
    {
        public const string All = "crm.automation.*";
        public const string Read = "crm.automation.read";
        public const string Manage = "crm.automation.manage";
    }

    public static class Ai
    {
        public const string All = "crm.ai.*";
        public const string Read = "crm.ai.read";
        public const string Execute = "crm.ai.execute";
    }

    public static class Reports
    {
        public const string All = "crm.reports.*";
        public const string Read = "crm.reports.read";
    }

    public static IReadOnlyCollection<string> GetAllPermissions() =>
    [
        Leads.Read, Leads.Create, Leads.Update, Leads.Delete,
        Contacts.Read, Contacts.Create, Contacts.Update, Contacts.Delete,
        Organizations.Read, Organizations.Create, Organizations.Update, Organizations.Delete,
        Companies.Read, Companies.Create, Companies.Update, Companies.Delete,
        Pipeline.Read, Pipeline.Manage,
        Opportunities.Read, Opportunities.Create, Opportunities.Update, Opportunities.Delete,
        Activities.Read, Activities.Create, Activities.Update, Activities.Delete,
        Tasks.Read, Tasks.Create, Tasks.Update, Tasks.Delete,
        Calendar.Read, Calendar.Create, Calendar.Update, Calendar.Delete,
        Forms.Read, Forms.Create, Forms.Update, Forms.Delete,
        Products.Read, Products.Create, Products.Update, Products.Delete,
        Files.Read, Files.Upload, Files.Delete,
        CustomFields.Read, CustomFields.Manage,
        Team.Read, Team.Manage,
        Communication.Read, Communication.Write, Communication.Templates,
        Integrations.Read, Integrations.Manage,
        Automation.Read, Automation.Manage,
        Ai.Read, Ai.Execute,
        Reports.Read
    ];
}
