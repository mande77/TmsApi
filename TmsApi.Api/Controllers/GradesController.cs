using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace TmsApi.Api.Controllers;

public class SubmitGradeRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "StudentId must be a positive integer.")]
    public int StudentId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "CourseId must be a positive integer.")]
    public int CourseId { get; init; }

    [Range(0, 100, ErrorMessage = "Score must be between 0 and 100.")]
    public int Score { get; init; }
}

[ApiController]
[Route("api/grades")]
[Produces("application/json")]
public class GradesController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult SubmitGrade(
        [FromBody] SubmitGradeRequest request,
        CancellationToken ct)
    {
        // Demo-only persistence: no database write in this lab.
        // A real implementation would persist the grade and return its record id.
        var recordId = $"GRD-{Guid.NewGuid():N}"[..12];

        return Ok(new
        {
            id = recordId,
            success = true
        });
    }
}
