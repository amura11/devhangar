using System.Text.Json.Serialization;
using DevHangar.Api.Endpoints;
using DevHangar.Api.Http;
using DevHangar.Api.Hubs;
using DevHangar.Core;
using DevHangar.Core.Abstractions;
using DevHangar.Data;

var builder = WebApplication.CreateBuilder(args);
var options = ReadOptions(builder.Configuration);

builder.Services.AddDevHangarCore(options);
builder.Services.AddDevHangarData(Path.Combine(options.DataDir, "devhangar.db"));
builder.Services.AddSingleton<IOperationEvents, SignalROperationEvents>();
builder.Services.AddSingleton<TerminalSessions>();

builder.Services.AddExceptionHandler<DevHangarExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services
    .AddSignalR()
    .AddJsonProtocol(json => json.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.Services.MigrateDevHangarDatabase();
await app.Services.GetRequiredService<IConfigStore>().InitializeAsync(CancellationToken.None);

app.UseExceptionHandler();
app.UseMiddleware<SameOriginMiddleware>();
app.UseMiddleware<AuthMiddleware>();

app.MapAuthEndpoints();
app.MapSshEndpoints();
app.MapSystemEndpoints();
app.MapWorkspaceEndpoints();
app.MapWorkspaceConfigEndpoints();
app.MapTemplateEndpoints();
app.MapOperationEndpoints();
app.MapSettingsEndpoints();
app.MapCredentialEndpoints();
app.MapHostKeyEndpoints();
app.MapCatalogEndpoints();
app.MapDiskEndpoints();
app.MapUpdateEndpoints();
app.MapEnvironmentEndpoints();
app.MapHub<EventsHub>("/hubs/events");
app.MapHub<TerminalHub>("/hubs/terminal");

// The built SvelteKit app (web/build) is copied into wwwroot for production images.
// In development the Vite dev server (port 5173) serves the UI and proxies /api and /hubs here.
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html");

await app.RunAsync();

static DevHangarOptions ReadOptions(IConfiguration configuration)
{
    var dataDir = configuration["DEVHANGAR_DATA_DIR"];

    if (string.IsNullOrWhiteSpace(dataDir) || !Path.IsPathRooted(dataDir))
    {
        throw new InvalidOperationException("DEVHANGAR_DATA_DIR must be set to an absolute path (see docs/DESIGN.md §5.2).");
    }

    Directory.CreateDirectory(dataDir);

    return new DevHangarOptions
    {
        DataDir = dataDir,
        SshAuthSock = configuration["DEVHANGAR_SSH_AUTH_SOCK"],
        DockerHost = configuration["DOCKER_HOST"] ?? "unix:///var/run/docker.sock",
        DevcontainerCli = configuration["DEVHANGAR_DEVCONTAINER_CLI"] ?? "devcontainer",
        Version = configuration["DEVHANGAR_VERSION"] ?? "dev",
        UpdaterImage = configuration["DEVHANGAR_UPDATER_IMAGE"],
        SelfUpdateEnabled = IsTurnedOn(configuration["DEVHANGAR_SELF_UPDATE"]),
        SshPort = ReadPort(configuration["DEVHANGAR_SSH_PORT"], 2222),
        SshdPath = configuration["DEVHANGAR_SSHD"] ?? "/usr/sbin/sshd",
        AuthRequired = !string.Equals(configuration["DEVHANGAR_AUTH"], "disabled", StringComparison.OrdinalIgnoreCase),
        AdminPassword = configuration["DEVHANGAR_ADMIN_PASSWORD"],
        ResetPassword = IsTurnedOn(configuration["DEVHANGAR_RESET_PASSWORD"]),
    };
}

static int ReadPort(string? value, int fallback)
{
    var parsed = int.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out var port);

    return parsed && port is >= 0 and <= 65535 ? port : fallback;
}

static bool IsTurnedOn(string? value)
{
    return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) || value == "1";
}

public partial class Program;
