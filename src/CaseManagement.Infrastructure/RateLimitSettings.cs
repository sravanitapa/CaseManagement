
namespace CaseManagement.Infrastructure;

public class RateLimitSettings
{
    public int AuthPermitLimit { get; set; } = 10;  //requests allowed per window, per IP
    public int WindowSeconds { get; set; } = 60;
}
