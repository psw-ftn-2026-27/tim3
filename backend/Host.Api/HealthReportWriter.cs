using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Host.Api;

// Writes the health report as JSON: the overall status and, per external service, its known
// state. The default writer would show only the overall status.
public static class HealthReportWriter
{
    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        var body = new
        {
            Status = report.Status.ToString(),
            Services = report.Entries.SelectMany(entry => entry.Value.Data.Values).ToList(),
        };
        return context.Response.WriteAsJsonAsync(body);
    }
}
