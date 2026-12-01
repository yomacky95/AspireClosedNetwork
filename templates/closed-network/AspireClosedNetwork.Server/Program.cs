using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddAzureNpgsqlDataSource("appdb", configureDataSourceBuilder: dataSource =>
{
    if (!builder.Environment.IsDevelopment())
    {
        dataSource.ConnectionStringBuilder.SslMode = SslMode.VerifyFull;
    }
});
if (!builder.Environment.IsDevelopment())
{
    builder.AddAzureKeyVaultClient("vault");
}

var app = builder.Build();

app.MapDefaultEndpoints();
app.MapHealthChecks("/api/status", new HealthCheckOptions
{
    ResponseWriter = (context, report) => context.Response.WriteAsJsonAsync(new
    {
        status = report.Status.ToString(),
        checks = report.Entries.Select(check => new { name = check.Key, status = check.Value.Status.ToString() })
    }, context.RequestAborted)
});

app.UseFileServer();
app.Run();
