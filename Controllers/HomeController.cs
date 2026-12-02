using FireGuardIoT.Models;
using FireGuardIoT.Services;
using Microsoft.AspNetCore.Mvc;
using QRCoder;
using System.Diagnostics;

namespace FireGuardIoT.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly DeviceStateService _state;

        public HomeController(ILogger<HomeController> logger, DeviceStateService state)
        {
            _logger = logger;
            _state = state;
        }

        public IActionResult Index()
        {
            return View(_state.GetPublicState());
        }

        [HttpGet("qr")]
        public IActionResult Qr()
        {
            var publicUrl = $"{Request.Scheme}://{Request.Host}{Url.Action(nameof(Index), "Home")}";
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(publicUrl, QRCodeGenerator.ECCLevel.Q);
            var svg = new SvgQRCode(data).GetGraphic(8, "#f8fbff", "#09111f");
            return Content(svg, "image/svg+xml");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
