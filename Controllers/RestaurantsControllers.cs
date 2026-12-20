
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

using AddisEats.Api.DTOs;
using AddisEats.Api.Services.RestaurantService;
using AddisEats.Api.Services.FileStorage;
using AddisEats.Api.Mappers;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/restaurant")]
public class RestaurantController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;
    private readonly IFileStorage _fileStorage;

    public RestaurantController(
        IRestaurantService restaurantService,
        IFileStorage fileStorage)
    {
        _restaurantService = restaurantService;
        _fileStorage = fileStorage;
    }

    // GET: api/v1/restaurant
    [HttpGet]
    [AllowAnonymous]
    public ActionResult<RestaurantDTO> GetAll(
        [FromQuery] RestaurantQueryDTO query)
    {
        var result = _restaurantService.GetAll(query);

        if (result == null)
        {
            return NotFound();
        }

        var dtos = result.Select(r => r.ToDTOs()).ToList();

        return Ok(dtos);
    }

    // GET: api/v1/restaurant/{id}
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public ActionResult<RestaurantDTO> GetById(int id)
    {
        var result = _restaurantService.GetById(id);

        if (result == null)
        {
            return NotFound(new { code = "RESTAURANT_NOT_FOUND", message = "Restaurant was not found." });
        }

        return Ok(result.ToDTOs());
    }

    // POST: api/v1/restaurant/{id}/menu-photo
    [HttpPost("{id:int}/menu-photo")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadMenuPhoto(
        int id,
        IFormFile file,
        CancellationToken ct)
    {
        // 1. Find restaurant
        var restaurant = _restaurantService.GetById(id);

        if (restaurant is null)
        {
            return NotFound();
        }

        // 2. Verify restaurant ownership
        var userPhone = User.FindFirstValue(ClaimTypes.MobilePhone);

        if (userPhone is null ||
            restaurant.OwnerAddress != userPhone)
        {
            return Forbid();
        }

        // 3. Validate file size
        const long maxFileSize = 5 * 1024 * 1024;

        if (file is null || file.Length == 0)
        {
            return BadRequest("File is empty.");
        }

        if (file.Length > maxFileSize)
        {
            return BadRequest("File exceeds the 5 MB limit.");
        }

        // 4. Validate extension
        var extension = Path.GetExtension(file.FileName)
            .ToLowerInvariant();

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };

        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest("Unsupported file extension.");
        }

        // 5. Validate declared content type
        var allowedContentTypes = new[]
        {
            "image/jpeg",
            "image/png"
        };

        var declaredContentType = file.ContentType.ToLowerInvariant();

        if (!allowedContentTypes.Contains(declaredContentType))
        {
            return BadRequest("Unsupported content type.");
        }

        // 6. Inspect actual file signature
        await using var stream = file.OpenReadStream();

        byte[] header = new byte[8];

        int bytesRead = await stream.ReadAsync(
            header.AsMemory(0, header.Length),
            ct
        );

        bool isJpeg =
            bytesRead >= 3 &&
            header[0] == 0xFF &&
            header[1] == 0xD8 &&
            header[2] == 0xFF;

        byte[] pngSignature =
        {
            0x89, 0x50, 0x4E, 0x47,
            0x0D, 0x0A, 0x1A, 0x0A
        };

        bool isPng =
            bytesRead == 8 &&
            header.SequenceEqual(pngSignature);

        if (!isJpeg && !isPng)
        {
            return BadRequest("Invalid image file.");
        }

        // Match extension and declared type to actual signature
        string verifiedContentType = isJpeg
            ? "image/jpeg"
            : "image/png";

        bool validExtensionAndType =
            isJpeg
                ? (extension == ".jpg" || extension == ".jpeg")
                    && declaredContentType == "image/jpeg"
                : extension == ".png"
                    && declaredContentType == "image/png";

        if (!validExtensionAndType)
        {
            return BadRequest("File extension or content type does not match the image.");
        }

        // Rewind stream after reading signature
        stream.Position = 0;

        // 7. Generate server-side filename
        var storedName = $"{Guid.NewGuid()}{extension}";

        // 8. Save image
        await _fileStorage.SaveAsync(stream, storedName, ct);

        // 9. Store file information on restaurant
        restaurant.MenuPhotoStoredName = storedName;
        restaurant.MenuPhotoContentType = verifiedContentType;
        restaurant.MenuPhotoOriginalName = Path.GetFileName(file.FileName);

        // 10. Return HTTP 201 Created with Location header
        return CreatedAtAction(
            nameof(GetMenuPhoto),
            new { id = restaurant.Id },
            new { restaurantId = restaurant.Id }
        );
    }

    // GET: api/v1/restaurant/{id}/menu-photo
    [HttpGet("{id:int}/menu-photo")]
    [AllowAnonymous]
    public async Task<IActionResult> GetMenuPhoto(
        int id,
        CancellationToken ct)
    {
        var restaurant = _restaurantService.GetById(id);

        if (restaurant is null ||
            restaurant.MenuPhotoStoredName is null ||
            restaurant.MenuPhotoContentType is null)
        {
            return NotFound();
        }

        var stream = await _fileStorage.OpenAsync(
            restaurant.MenuPhotoStoredName,
            ct
        );

        if (stream is null)
        {
            return NotFound();
        }

        // Public menu photos can be cached for 7 days
        Response.Headers["Cache-Control"] = "public, max-age=604800";

        return File(
            stream,
            restaurant.MenuPhotoContentType,
            enableRangeProcessing: true
        );
    }

    [AllowAnonymous]
    [HttpGet("{*anything}")]
    public IActionResult NotFoundCatchAll() => NotFound();
}
