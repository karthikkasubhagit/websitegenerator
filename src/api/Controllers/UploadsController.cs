using AiWebsiteBuilder.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AiWebsiteBuilder.Api.Controllers;

[ApiController]
[Route("api/uploads")]
public sealed class UploadsController(IImageUploadService imageUploadService) : ControllerBase
{
    [HttpPost("images")]
    [RequestSizeLimit(60 * 1024 * 1024)]
    public async Task<IActionResult> UploadImages([FromForm] string? tempRequestId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await imageUploadService.UploadAsync(Request.Form.Files, tempRequestId, cancellationToken);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
