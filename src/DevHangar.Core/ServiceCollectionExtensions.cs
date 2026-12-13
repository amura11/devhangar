using DevHangar.Core.Abstractions;
using DevHangar.Core.Checks;
using DevHangar.Core.Credentials;
using DevHangar.Core.Git;
using DevHangar.Core.Infrastructure;
using DevHangar.Core.Operations;
using DevHangar.Core.Settings;
using DevHangar.Core.Status;
using DevHangar.Core.Templates;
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
        services.AddSingleton<IProcessRunner, ProcessRunner>();
        services.AddSingleton<IContainerEngine, DockerEngine>();
        services.AddSingleton<IOperationScheduler, OperationScheduler>();
        services.AddSingleton<IWorkspaceFileSystem, LocalWorkspaceFileSystem>();
        services.AddSingleton<IConfigStore, GitConfigStore>();
        services.AddSingleton<IGitClient, GitCliClient>();
        services.AddSingleton<IDevcontainerCli, DevcontainerCliClient>();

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
        services.AddScoped<IOperationRunner, OperationRunner>();

        services.AddScoped<WorkspaceStatusReconciler>();
        services.AddScoped<ISelfCheckService, SelfCheckService>();

        services.AddHostedService<OperationDispatcher>();
        services.AddHostedService<ReconcilerService>();
        services.AddHostedService<StartupCheckService>();

        return services;
    }
}
