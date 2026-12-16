namespace GeezTour.Api.Models;

public static class AppRoles
{
    public const string Visitor = "Visitor";
    public const string ContentManager = "ContentManager";
    public const string Admin = "Admin";

    public static readonly string[] All = [Visitor, ContentManager, Admin];
}
