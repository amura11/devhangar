using DevHangar.Core.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DevHangar.Data;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDevHangarData(this IServiceCollection services, string databasePath)
    {
        services.AddDbContext<DevHangarDb>(options => options.UseSqlite($"Data Source={databasePath}"));

        services.AddScoped<IWorkspaceStore, WorkspaceStore>();
        services.AddScoped<IOperationStore, OperationStore>();
        services.AddScoped<ICredentialStore, CredentialStore>();
        services.AddScoped<ITemplateStore, TemplateStore>();
        services.AddScoped<ISettingsStore, SettingsStore>();
        services.AddScoped<IEnvironmentVariableStore, EnvironmentVariableStore>();
        services.AddScoped<DevHangar.Core.Updates.IDatabaseBackup, SqliteDatabaseBackup>();

        return services;
    }

    public static void MigrateDevHangarDatabase(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DevHangarDb>();

        db.Database.Migrate();
    }
}
