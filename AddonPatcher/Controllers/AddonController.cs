using AddonPatcher.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AddonPatcher.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AddonController : ControllerBase
    {
        private readonly AddonService _addonService;

        public AddonController (AddonService addonService)
        {
            _addonService = addonService;
        }

        [HttpPost("patch")]
        [RequestSizeLimit(500_000_000)] // 50MB
        public async Task<IActionResult> PatchAddon(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");
            var ext = Path.GetExtension(file.FileName).ToLower();

            if (ext != ".mcaddon" && ext != ".mcpack" && ext != ".zip")
            {
                return BadRequest("Invalid file type.");
            }

            var (data, fileName) = await _addonService.ProcessAddon(file);

            return File(data, "application/octet-stream", fileName);
        }
    }
}
