namespace Project.Api.Security;

public class DataProtectionSettings
{
    public const string SectionName = "DataProtection";

    public string KeysPath { get; set; } = string.Empty;
}
