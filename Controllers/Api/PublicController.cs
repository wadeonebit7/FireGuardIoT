using FireGuardIoT.Services;
using Microsoft.AspNetCore.Mvc;

namespace FireGuardIoT.Controllers.Api;

[ApiController]
[Route("api/public")]
public sealed class PublicController(DeviceStateService state) : ControllerBase
{
    [HttpGet("state")]
    [ResponseCache(Duration = 0, NoStore = true)]
    public IActionResult GetState() => Ok(state.GetPublicState());
}
