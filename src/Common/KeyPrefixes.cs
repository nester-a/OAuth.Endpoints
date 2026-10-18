namespace OAuth.Endpoints.Common;

internal static class KeyPrefixes
{
    internal static string Binders = Guid.NewGuid().ToString();
    internal static string Handlers = Guid.NewGuid().ToString();
}