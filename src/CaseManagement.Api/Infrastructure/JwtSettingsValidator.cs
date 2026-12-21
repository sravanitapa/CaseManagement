using System.Text;
using CaseManagement.Infrastructure.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CaseManagement.Api.Infrastructure;

/// <summary>
/// Checks the JwtSettings when the app starts. A missing, short or demo signing
/// key stops the app immediately, instead of quietly issuing weak tokens.
/// </summary>
public sealed class JwtSettingsValidator(IHostEnvironment environment) : IValidateOptions<JwtSettings>
{
    //HS256 signing needs a key of at least 256 bits = 32 bytes.
    public const int MinKeyBytes = 32;

    public ValidateOptionsResult Validate(string? name, JwtSettings options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Key))
        {
            failures.Add("JwtSettings:Key is missing. Set the JwtSettings__Key environment variable " +
                         "(Development uses the key in appsettings.Development.json).");
        }
        else
        {
            if (Encoding.UTF8.GetByteCount(options.Key) < MinKeyBytes)
            {
                failures.Add($"JwtSettings:Key must be at least {MinKeyBytes} bytes (256 bits) long.");
            }

            //The sample key contains the word "demo". Outside Development it must never be used.
            if (!environment.IsDevelopment() &&
                options.Key.Contains("demo", StringComparison.OrdinalIgnoreCase))
            {
                failures.Add("JwtSettings:Key looks like the demo key. Use a unique random key outside Development.");
            }
        }

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("JwtSettings:Issuer is missing.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("JwtSettings:Audience is missing.");
        }

        if (options.ExpiryMinutes <= 0)
        {
            failures.Add("JwtSettings:ExpiryMinutes must be greater than 0.");
        }

        if (options.RefreshTokenDays <= 0)
        {
            failures.Add("JwtSettings:RefreshTokenDays must be greater than 0.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
