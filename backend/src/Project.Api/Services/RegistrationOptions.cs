namespace Project.Api.Services;

public class RegistrationOptions
{
    public const string SectionName = "Registration";

    // The invitation code of the BETA; it comes only from the secret configuration of the server
    public string InviteCode { get; set; } = string.Empty;

    // When true, the registration needs neither the invitation code nor the adult confirmation (feature 028); false by default
    public bool Open { get; set; }
}
