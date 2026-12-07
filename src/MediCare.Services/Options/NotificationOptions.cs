namespace MediCare.Services.Options;

/// <summary>Bound from appsettings.json. All keys are PLACEHOLDERS — never commit real keys.</summary>
public class TwilioOptions
{
    public bool Enabled { get; set; } = false;
    public string AccountSid { get; set; } = string.Empty;
    public string AuthToken { get; set; } = string.Empty;
    public string FromNumber { get; set; } = string.Empty;
}

public class SendGridOptions
{
    public bool Enabled { get; set; } = false;
    public string ApiKey { get; set; } = string.Empty;
    public string FromEmail { get; set; } = "noreply@medicare.com";
    public string FromName { get; set; } = "MediCare Clinic";
}
