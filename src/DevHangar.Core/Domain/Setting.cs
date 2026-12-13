namespace DevHangar.Core.Domain;

public class Setting
{
    public const string SshHostAliasKey = "SshHostAlias";

    public string Key { get; set; } = "";

    public string Value { get; set; } = "";
}
