using Microsoft.AspNetCore.Mvc;
using NikanCRM.Services;

namespace NikanCRM.Controllers;

[ApiController]
[Route("api/system/time")]
public sealed class SystemTimeController : ControllerBase
{
    private readonly ISystemClock _clock;

    public SystemTimeController(ISystemClock clock)
    {
        _clock = clock;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var utc = _clock.UtcNow;
        var tehran = _clock.TehranNow;

        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        Response.Headers.Pragma = "no-cache";

        return Ok(new
        {
            utc = utc.ToString("O"),
            tehran = tehran.ToString("O"),
            unixTimeMilliseconds = utc.ToUnixTimeMilliseconds(),
            jalali = _clock.GetJalaliDateTime(tehran),
            timeZone = "Asia/Tehran"
        });
    }
}
