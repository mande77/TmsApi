namespace TmsApi.Application.Interfaces;

/// <summary>Lightweight read-only projection used by the cache layer.</summary>
public record CourseDto(int Id, string Title, string Code, int MaxCapacity);

public interface ICachedCourseService
{
    Task<CourseDto?> GetCourseAsync(string code, CancellationToken ct);
    Task<List<CourseDto>> GetAllCoursesAsync(CancellationToken ct);
    Task InvalidateCourseCacheAsync(CancellationToken ct);
}
