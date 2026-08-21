using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using TmsApi.Api.Hubs;
using TmsApi.Application.DTOs;
using TmsApi.Application.Hubs;
using TmsApi.Application.Interfaces;

namespace TmsApi.Api.Controllers;

[ApiController]
[Route("api/courses/{courseId:int}/enrollments")]
[Tags("Enrollments")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class EnrollmentsController(
    ICourseService courseService,
    IEnrollmentService enrollmentService,
    IHubContext<TmsHub, ITmsHubClient> hubContext,
    ILogger<EnrollmentsController> logger) : ControllerBase
{
    // ==========================================
    // GET: api/courses/{courseId}/enrollments
    // ==========================================
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<EnrollmentResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAll(
        int courseId,
        CancellationToken ct)
    {
        var course = await courseService.GetByIdAsync(courseId, ct);
        if (course is null)
            return NotFound();

        var enrollments = await enrollmentService.GetByCourseAsync(courseId, ct);
        return Ok(enrollments);
    }

    [HttpGet("{id:int}", Name = nameof(GetEnrollment))]
    [ProducesResponseType(typeof(EnrollmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEnrollment(
        int courseId,
        int id,
        CancellationToken ct)
    {
        var enrollment = await enrollmentService.GetByIdAsync(
            courseId,
            id,
            ct);

        if (enrollment is null)
            return NotFound();

        return Ok(enrollment);
    }

    [HttpPost]
    [ProducesResponseType(typeof(EnrollmentResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EnrollStudent(
        int courseId,
        [FromBody] EnrollStudentRequest request,
        CancellationToken ct)
    {
        var course = await courseService.GetByIdAsync(
            courseId,
            ct);

        if (course is null)
            return NotFound();

        if (course.EnrollmentCount >= course.MaxCapacity)
        {
            return Conflict(ProblemDetailsFactory.CreateProblemDetails(
                HttpContext,
                statusCode: StatusCodes.Status409Conflict,
                title: "Course is full",
                detail: $"Course '{course.Title}' has reached its maximum capacity of {course.MaxCapacity}."));
        }

        var enrollment = await enrollmentService.CreateAsync(
            courseId,
            request,
            ct);

        return CreatedAtAction(
            nameof(GetEnrollment),
            new
            {
                courseId,
                id = enrollment.Id
            },
            enrollment);
    }

    // ==========================================
    // Real-Time SignalR Endpoints
    // ==========================================

    [HttpPost("{id:int}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Approve(
        int courseId,
        int id,
        CancellationToken ct)
    {
        try
        {
            var isApproved = await enrollmentService.ApproveAsync(courseId, id, ct);

            if (!isApproved)
            {
                logger.LogWarning("Approve failed: Enrollment ID {EnrollmentId} in Course {CourseId} not found.", id,
                    courseId);
                return NotFound(new { message = $"Enrollment ID {id} in Course {courseId} not found." });
            }

            // Safe SignalR Dispatch
            try
            {
                await hubContext.Clients.All.ReceiveEnrollmentStatusUpdated(id.ToString(), "Approved");
            }
            catch (Exception hubEx)
            {
                // SignalR መላክ ባይችል እንኳ የ Database update-ን እንዳያበላሸው Log ብቻ ማድረግ
                logger.LogError(hubEx, "Failed to broadcast SignalR update for Enrollment ID {EnrollmentId}", id);
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while approving enrollment ID: {EnrollmentId}", id);

            return StatusCode(StatusCodes.Status500InternalServerError, ProblemDetailsFactory.CreateProblemDetails(
                HttpContext,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Approve Operation Failed",
                detail: ex.InnerException?.Message ?? ex.Message));
        }
    }

    [HttpPost("{id:int}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Reject(
        int courseId,
        int id,
        CancellationToken ct)
    {
        try
        {
            var isRejected = await enrollmentService.RejectAsync(courseId, id, ct);

            if (!isRejected)
            {
                logger.LogWarning("Reject failed: Enrollment ID {EnrollmentId} in Course {CourseId} not found.", id,
                    courseId);
                return NotFound(new { message = $"Enrollment ID {id} in Course {courseId} not found." });
            }

            // Safe SignalR Dispatch
            try
            {
                await hubContext.Clients.All.ReceiveEnrollmentStatusUpdated(id.ToString(), "Rejected");
            }
            catch (Exception hubEx)
            {
                logger.LogError(hubEx, "Failed to broadcast SignalR update for Enrollment ID {EnrollmentId}", id);
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while rejecting enrollment ID: {EnrollmentId}", id);

            return StatusCode(StatusCodes.Status500InternalServerError, ProblemDetailsFactory.CreateProblemDetails(
                HttpContext,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Reject Operation Failed",
                detail: ex.InnerException?.Message ?? ex.Message));
        }
    }
}