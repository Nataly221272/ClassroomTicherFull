using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Contracts.Profile;
using SmartUniversity.Identity.Api.Services;

namespace SmartUniversity.Identity.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile")]
public sealed class ProfileController : ControllerBase
{
    private readonly ProfileService _profileService;

    public ProfileController(ProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(TeacherProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var profile = await _profileService.GetAsync(userId, cancellationToken);
        if (profile is null)
        {
            return Problem(detail: "Профиль не найден.", statusCode: StatusCodes.Status404NotFound, title: "Не найдено");
        }

        return Ok(profile);
    }

    [HttpPut]
    [ProducesResponseType(typeof(TeacherProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update([FromBody] UpdateTeacherProfileRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var (profile, errors) = await _profileService.UpdateAsync(userId, request, cancellationToken);
        if (profile is null)
        {
            return Problem(
                detail: string.Join(" ", errors),
                statusCode: StatusCodes.Status400BadRequest,
                title: "Не удалось обновить профиль");
        }

        return Ok(profile);
    }

    [HttpPost("photo")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    [ProducesResponseType(typeof(TeacherProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadPhoto(IFormFile file, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        if (file is null)
        {
            return Problem(detail: "Файл не передан.", statusCode: StatusCodes.Status400BadRequest, title: "Ошибка загрузки");
        }

        var (profile, error) = await _profileService.UploadPhotoAsync(userId, file, cancellationToken);
        if (profile is null)
        {
            return Problem(detail: error, statusCode: StatusCodes.Status400BadRequest, title: "Ошибка загрузки");
        }

        return Ok(profile);
    }

    [HttpDelete("photo")]
    [ProducesResponseType(typeof(TeacherProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeletePhoto(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var (profile, error) = await _profileService.DeletePhotoAsync(userId, cancellationToken);
        if (profile is null)
        {
            return Problem(detail: error, statusCode: StatusCodes.Status400BadRequest, title: "Ошибка удаления");
        }

        return Ok(profile);
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);
}
