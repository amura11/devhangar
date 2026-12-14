using DevHangar.Core.Abstractions;
using DevHangar.Core.Auth;
using DevHangar.Core.Backup;
using DevHangar.Core.Catalog;
using DevHangar.Core.Checks;
using DevHangar.Core.Credentials;
using DevHangar.Core.Disk;
using DevHangar.Core.EnvVars;
using DevHangar.Core.Git;
using DevHangar.Core.Idle;
using DevHangar.Core.Infrastructure;
using DevHangar.Core.Operations;
using DevHangar.Core.Settings;
using DevHangar.Core.Ssh;
using DevHangar.Core.Stats;
using DevHangar.Core.Status;
using DevHangar.Core.Templates;
using DevHangar.Core.Updates;
using DevHangar.Core.Workspaces;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace DevHangar.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDevHangarCore(this IServiceCollection services, DevHangarOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton(TimeProvider.System);

        var keysDirectory = new DirectoryInfo(Path.Combine(options.DataDir, "keys"));
        services
            .AddDataProtection()
            .SetApplicationName("DevHangar")
            .PersistKeysToFileSystem(keysDirectory);

        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        services.AddSingleton<IDataDirectoryProbe, DataDirectoryProbe>();
        services.AddSingleton<IKnownHosts, KnownHostsFile>();
        services.AddSingleton<IStatsSubscriptions, StatsSubscriptions>();
        services.AddSingleton<SshServerStatus>();
        services.AddSingleton<IAuthorizedKeys, AuthorizedKeysFile>();
        services.AddSingleton<AuthSecrets>();
        services.AddSingleton<LoginThrottle>();
        services.AddSingleton<SessionTokens>();
        services.AddSingleton<IdlePolicy>();
        services.AddHttpClient<ICatalogSource, HttpCatalogSource>();
        services.AddHttpClient<IRegistryClient, HttpRegistryClient>();
        services.AddSingleton<UpdateCache>();
        services.AddSingleton<ISelfUpdateHost, DockerSelfUpdateHost>();
        services.AddSingleton<IProcessRunner, ProcessRunner>();
        services.AddSingleton<ISshKeyTool, SshKeygenTool>();
        services.AddSingleton<IContainerEngine, DockerEngine>();
        services.AddSingleton<IOperationScheduler, OperationScheduler>();
        services.AddSingleton<IWorkspaceFileSystem, LocalWorkspaceFileSystem>();
        services.AddSingleton<IConfigStore, GitConfigStore>();
        services.AddSingleton<IGitClient, GitCliClient>();
        services.AddSingleton<IDevcontainerCli, DevcontainerCliClient>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISshServerService, SshServerService>();
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<IWorkspaceConfigService, WorkspaceConfigService>();
        services.AddScoped<ITemplateService, TemplateService>();
        services.AddScoped<IWorkspaceGitService, WorkspaceGitService>();
        services.AddScoped<ICredentialService, CredentialService>();
        services.AddScoped<IGitAuthProvider, GitAuthProvider>();
        services.AddScoped<IHostKeyService, HostKeyService>();
        services.AddScoped<IOperationService, OperationService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<ISystemService, SystemService>();
        services.AddScoped<IWorkspaceRuntimeService, WorkspaceRuntimeService>();
        services.AddScoped<IGitIdentityApplier, GitIdentityApplier>();
        services.AddScoped<IEnvironmentResolver, EnvironmentResolver>();
        services.AddScoped<IEnvironmentApplier, EnvironmentApplier>();
        services.AddScoped<IEnvironmentVariableService, EnvironmentVariableService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IDiskService, DiskService>();
        services.AddScoped<IConfigBackupService, ConfigBackupService>();
        services.AddScoped<IUpdateService, UpdateService>();
        services.AddScoped<UpdateAutomation>();
        services.AddScoped<IdleStopper>();
        services.AddScoped<AutoStarter>();
        services.AddScoped<StatsPublisher>();
        services.AddScoped<IOperationRunner, OperationRunner>();

        services.AddScoped<WorkspaceStatusReconciler>();
        services.AddScoped<ISelfCheckService, SelfCheckService>();

        services.AddHostedService<AuthInitializer>();
        services.AddHostedService<EmbeddedSshService>();
        services.AddHostedService<OperationDispatcher>();
        services.AddHostedService<ReconcilerService>();
        services.AddHostedService<StartupCheckService>();
        services.AddHostedService<AutoStartService>();
        services.AddHostedService<IdleStopService>();
        services.AddHostedService<StatsService>();
        services.AddHostedService<ConfigBackupScheduler>();
        services.AddHostedService<UpdateCheckService>();

        return services;
    }
}
