using TmsApi.Application.DTOs;
using TmsApi.Domain.Entities;


namespace TmsApi.Application.Interfaces;

public interface ICourseService
{
    Task<CourseResponseDto?> GetByIdAsync(
        int id,
        CancellationToken ct);


    Task<Course?> GetByCodeAsync(
        string code,
        CancellationToken ct);


    Task<List<Course>> GetAllAsync(
        CancellationToken ct);


    Task<CourseResponseDto> CreateAsync(
        CreateCourseRequest request,
        CancellationToken ct);


    Task<bool> CodeExistsAsync(
        string code,
        CancellationToken ct);


    Task<PagedResponse<CourseResponseDto>> GetCoursesAsync(
        PagedRequest request,
        CancellationToken ct);

    Task<CourseResponseDto?> UpdateAsync(
        int id,
        UpdateCourseRequest request,
        CancellationToken ct);

    /// <summary>
    /// Deletes a course. Returns false when the course does not exist.
    /// When <paramref name="force"/> is false, throws
    /// <see cref="CourseHasEnrollmentsException"/> if the course still has
    /// enrollments (caller should map that to 409 Conflict). When true,
    /// the course's enrollments are removed along with the course.
    /// </summary>
    Task<bool> DeleteAsync(
        int id,
        bool force = false,
        CancellationToken ct = default);
}