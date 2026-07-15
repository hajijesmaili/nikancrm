namespace NikanCRM.Services;

public static class SmsTemplateRenderer
{
    public static string Render(string template, IReadOnlyDictionary<string, string?> values)
    {
        if (string.IsNullOrWhiteSpace(template)) return string.Empty;

        var result = template;
        foreach (var item in values)
        {
            var value = item.Value ?? string.Empty;
            result = result.Replace("{{" + item.Key + "}}", value, StringComparison.OrdinalIgnoreCase)
                           .Replace("{" + item.Key + "}", value, StringComparison.OrdinalIgnoreCase);
        }

        return result;
    }
}
