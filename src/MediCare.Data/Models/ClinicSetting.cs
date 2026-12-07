using System.ComponentModel.DataAnnotations;

namespace MediCare.Data.Models;

/// <summary>Simple key/value clinic settings (name, phone, address, ...).</summary>
public class ClinicSetting
{
    [Key]
    public string Key { get; set; } = string.Empty;
    public string? Value { get; set; }
}
