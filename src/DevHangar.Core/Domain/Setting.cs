namespace DevHangar.Core.Domain;

public class Setting
{
    public const string SshHostAliasKey = "SshHostAlias";
    public const string DefaultGitNameKey = "DefaultGitName";
    public const string DefaultGitEmailKey = "DefaultGitEmail";
    public const string IdleStopEnabledKey = "IdleStopEnabled";
    public const string IdleStopMinutesKey = "IdleStopMinutes";
    public const string ConfigStoreRemoteUrlKey = "ConfigStoreRemoteUrl";
    public const string ConfigStoreCredentialIdKey = "ConfigStoreCredentialId";
    public const string ConfigStorePushIntervalHoursKey = "ConfigStorePushIntervalHours";

    public string Key { get; set; } = "";

    public string Value { get; set; } = "";
}
