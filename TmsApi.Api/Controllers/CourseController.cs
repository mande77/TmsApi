using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Infrastructure.Persistence;
using TmsApi.Infrastructure.Services;
namespace TmsApi.Api.Controllers;

[ApiController]
[Route("api/courses")]
[Produces("application/json")]
[Authorize(Roles = "Instructor,Admin")]
public class CourseController(
    ICourseService courseService,
    LinkGenerator linkGenerator,
    TmsDbContext dbContext,
    IAuthorizationService authorizationService
) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("{id:int}", Name = nameof(GetCourseById))]
    public async Task<IActionResult> GetCourseById(
        int id,
        CancellationToken ct)
    {
        var course = await courseService.GetByIdAsync(id, ct);


        if (course is null)
            return NotFound();


        var links = new List<LinkDto>();


        var self =
            linkGenerator.GetPathByName(
                HttpContext,
                nameof(GetCourseById),
                new { id }
            );


        if (self != null)
        {
            links.Add(
                new LinkDto(
                    self,
                    "self",
                    "GET"
                )
            );
        }


        return Ok(new CourseDetailDto
        {
            Id = course.Id,
            Code = course.Code,
            Title = course.Title,
            MaxCapacity = course.MaxCapacity,
            EnrollmentCount = course.EnrollmentCount,
            Links = links
        });
    }


    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetCourses(
        [FromQuery] PagedRequest request,
        CancellationToken ct)
    {
        var result =
            await courseService.GetCoursesAsync(
                request,
                ct
            );


        return Ok(result);
    }


    [HttpPost]
    public async Task<IActionResult> CreateCourse(
        CreateCourseRequest request,
        CancellationToken ct)
    {
        if (await courseService.CodeExistsAsync(
                request.Code,
                ct))
        {
            return Conflict(
                new ProblemDetails
                {
                    Title = "Course code already exists",
                    Status = 409
                }
            );
        }


        var result =
            await courseService.CreateAsync(
                request,
                ct
            );


        return CreatedAtAction(
            nameof(GetCourseById),
            new { id = result.Id },
            result
        );
    }


    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CourseResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateCourse(
        int id,
        UpdateCourseRequest request,
        CancellationToken ct)
    {
        var existing = await courseService.GetByIdAsync(id, ct);
        if (existing is null)
        {
            return NotFound(ProblemDetailsFactory.CreateProblemDetails(
                HttpContext,
                statusCode: StatusCodes.Status404NotFound,
                title: "Course not found",
                detail: $"Course with ID {id} does not exist."));
        }

        // Resource-based authorization: only the owning instructor or an admin may edit
        var course = await dbContext.Courses.FindAsync(new object[] { id }, ct);
        if (course != null)
        {
            var authResult = await authorizationService.AuthorizeAsync(User, course, "CanEditCourse");
            if (!authResult.Succeeded)
                return Forbid();
        }

        // Code change must not collide with a different course
        if (!string.Equals(existing.Code, request.Code, StringComparison.OrdinalIgnoreCase)
            && await courseService.CodeExistsAsync(request.Code, ct))
        {
            return Conflict(ProblemDetailsFactory.CreateProblemDetails(
                HttpContext,
                statusCode: StatusCodes.Status409Conflict,
                title: "Course code already exists",
                detail: $"Another course already uses code '{request.Code}'."));
        }

        var result = await courseService.UpdateAsync(id, request, ct);
        return Ok(result);
    }


    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCourse(
        int id,
        [FromQuery] bool force = false,
        CancellationToken ct = default)
    {
        var existing = await courseService.GetByIdAsync(id, ct);
        if (existing is null)
        {
            return NotFound(ProblemDetailsFactory.CreateProblemDetails(
                HttpContext,
                statusCode: StatusCodes.Status404NotFound,
                title: "Course not found",
                detail: $"Course with ID {id} does not exist."));
        }

        // Resource-based authorization: only the owning instructor or an admin may delete
        var course = await dbContext.Courses.FindAsync(new object[] { id }, ct);
        if (course != null)
        {
            var authResult = await authorizationService.AuthorizeAsync(User, course, "CanEditCourse");
            if (!authResult.Succeeded)
                return Forbid();
        }

        // Reject deletion while the course still has active enrollments.
        // The client performs an optimistic UI delete and rolls back on this 409.
        // Pass ?force=true to cascade-delete the course's enrollments as well.
        if (!force && existing.EnrollmentCount > 0)
        {
            return Conflict(ProblemDetailsFactory.CreateProblemDetails(
                HttpContext,
                statusCode: StatusCodes.Status409Conflict,
                title: "Cannot delete course",
                detail: "Cannot delete course: active student enrollments exist."));
        }

        try
        {
            await courseService.DeleteAsync(id, force, ct);
        }
        catch (TmsApi.Infrastructure.Services.CourseHasEnrollmentsException ex)
        {
            return Conflict(ProblemDetailsFactory.CreateProblemDetails(
                HttpContext,
                statusCode: StatusCodes.Status409Conflict,
                title: "Cannot delete course",
                detail: ex.Message));
        }

        return NoContent();
    }
}