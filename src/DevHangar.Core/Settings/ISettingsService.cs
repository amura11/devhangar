namespace DevHangar.Core.Settings;

public interface ISettingsService
{
    Task<AppSettings> GetAsync(CancellationToken cancellationToken);

    Task<AppSettings> UpdateAsync(AppSettings settings, CancellationToken cancellationToken);
}
