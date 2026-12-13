using DevHangar.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace DevHangar.Data;

public class DevHangarDb(DbContextOptions<DevHangarDb> options) : DbContext(options)
{
    public DbSet<Workspace> Workspaces => Set<Workspace>();

    public DbSet<Operation> Operations => Set<Operation>();

    public DbSet<GitCredential> Credentials => Set<GitCredential>();

    public DbSet<Template> Templates => Set<Template>();

    public DbSet<Setting> Settings => Set<Setting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Workspace>(entity =>
        {
            entity.HasIndex(workspace => workspace.Slug).IsUnique();
            entity.Property(workspace => workspace.Status).HasConversion<string>();
            entity.Property(workspace => workspace.ConfigSource).HasConversion<string>();
        });

        modelBuilder.Entity<Operation>(entity =>
        {
            entity.HasIndex(operation => operation.WorkspaceId);
            entity.Property(operation => operation.Kind).HasConversion<string>();
            entity.Property(operation => operation.State).HasConversion<string>();
        });

        modelBuilder.Entity<GitCredential>(entity =>
        {
            entity.Property(credential => credential.Kind).HasConversion<string>();
        });

        modelBuilder.Entity<Template>(entity =>
        {
            entity.HasIndex(template => template.Slug).IsUnique();
            entity.Property(template => template.Source).HasConversion<string>();
        });

        modelBuilder.Entity<Setting>().HasKey(setting => setting.Key);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetTextConverter>();
    }
}
