namespace TmsApi.Application.DTOs;

public class EnrollmentResponseDto
{
    public int Id { get; set; }

    public int CourseId { get; set; }

    public int StudentId { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime EnrolledAt { get; set; }
}