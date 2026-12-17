using System.Text;
using System.Text.Json;

namespace SmartUniversity.Mobile.Core.Authentication;

public static class AccessTokenUser
{
    public static string? Read(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return null;
        }

        var parts = accessToken.Split('.');
        if (parts.Length < 2)
        {
            return null;
        }

        try
        {
            var json = Encoding.UTF8.GetString(Decode(parts[1]));
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var id = Text(root, "sub")
                     ?? Text(root, "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");
            return string.IsNullOrWhiteSpace(id) ? null : id.Trim();
        }
        catch (FormatException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return value.GetString();
    }

    private static byte[] Decode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded = (padded.Length % 4) switch
        {
            2 => padded + "==",
            3 => padded + "=",
            0 => padded,
            _ => throw new FormatException()
        };
        return Convert.FromBase64String(padded);
    }
}
