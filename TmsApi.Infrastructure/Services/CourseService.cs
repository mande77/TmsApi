using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TmsApi.Application.DTOs;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;

namespace TmsApi.Infrastructure.Services;

public class CourseService : Application.Interfaces.ICourseService
{
    private readonly TmsDbContext _context;
    private readonly ILogger<CourseService> _logger;

    public CourseService(
        TmsDbContext context,
        ILogger<CourseService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<CourseResponseDto?> GetByIdAsync(
        int id,
        CancellationToken ct)
    {
        return await _context.Courses
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CourseResponseDto(
                c.Id,
                c.Code,
                c.Title,
                c.MaxCapacity,
                c.Enrollments.Count
            ))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<Course?> GetByCodeAsync(
        string code,
        CancellationToken ct)
    {
        return await _context.Courses
            .AsNoTracking()
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.Code == code, ct);
    }

    public async Task<List<Course>> GetAllAsync(
        CancellationToken ct)
    {
        return await _context.Courses
            .AsNoTracking()
            .Include(c => c.Enrollments)
            .ToListAsync(ct);
    }

    public async Task<CourseResponseDto> CreateAsync(
        CreateCourseRequest request,
        CancellationToken ct)
    {
        var course = new Course
        {
            Code = request.Code,
            Title = request.Title,
            MaxCapacity = request.MaxCapacity
        };

        _context.Courses.Add(course);

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Created course {CourseId} ({Code})",
            course.Id,
            course.Code);

        return (await GetByIdAsync(course.Id, ct))!;
    }

    public async Task<bool> CodeExistsAsync(
        string code,
        CancellationToken ct)
    {
        return await _context.Courses
            .AsNoTracking()
            .AnyAsync(c => c.Code == code, ct);
    }

    public async Task<PagedResponse<CourseResponseDto>> GetCoursesAsync(
        PagedRequest request,
        CancellationToken ct)
    {
        IQueryable<Course> query = _context.Courses.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(c =>
                EF.Functions.ILike(c.Title, $"%{request.Search}%") ||
                EF.Functions.ILike(c.Code, $"%{request.Search}%"));
        }

        var totalCount = await query.CountAsync(ct);

        query = request.OrderBy switch
        {
            "Code" => request.Descending
                ? query.OrderByDescending(c => c.Code)
                : query.OrderBy(c => c.Code),

            "MaxCapacity" => request.Descending
                ? query.OrderByDescending(c => c.MaxCapacity)
                : query.OrderBy(c => c.MaxCapacity),

            _ => request.Descending
                ? query.OrderByDescending(c => c.Title)
                : query.OrderBy(c => c.Title)
        };

        var items = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new CourseResponseDto(
                c.Id,
                c.Code,
                c.Title,
                c.MaxCapacity,
                c.Enrollments.Count
            ))
            .ToListAsync(ct);

        return new PagedResponse<CourseResponseDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        };
    }

    public async Task<CourseResponseDto?> UpdateAsync(
        int id,
        UpdateCourseRequest request,
        CancellationToken ct)
    {
        var course = await _context.Courses
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (course is null)
        {
            return null;
        }

        course.Code = request.Code;
        course.Title = request.Title;
        course.MaxCapacity = request.MaxCapacity;

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Updated course {CourseId} ({Code})",
            course.Id,
            course.Code);

        return await GetByIdAsync(course.Id, ct);
    }

    public async Task<bool> DeleteAsync(
        int id,
        bool force = false,
        CancellationToken ct = default)
    {
        var course = await _context.Courses
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (course is null)
        {
            return false;
        }

        if (!force && course.Enrollments.Count > 0)
        {
            throw new CourseHasEnrollmentsException(
                $"Course {course.Code} has {course.Enrollments.Count} active enrollment(s) and cannot be deleted.");
        }

        // Force delete: remove the course's enrollments first (cascade).
        if (force && course.Enrollments.Count > 0)
        {
            _context.Enrollments.RemoveRange(course.Enrollments);
            _logger.LogInformation(
                "Force delete: removing {Count} enrollment(s) for course {CourseId} ({Code})",
                course.Enrollments.Count,
                course.Id,
                course.Code);
        }

        _context.Courses.Remove(course);
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Deleted course {CourseId} ({Code})",
            course.Id,
            course.Code);

        return true;
    }
}

/// <summary>
/// Thrown when a delete operation targets a course that still has enrollments.
/// The API layer maps this to HTTP 409 Conflict with an RFC 7807 payload.
/// </summary>
public class CourseHasEnrollmentsException(string message) : Exception(message);