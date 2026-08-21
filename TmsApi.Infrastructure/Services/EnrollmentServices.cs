using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;

namespace TmsApi.Infrastructure.Services;

public class EnrollmentService : IEnrollmentService
{
    private readonly TmsDbContext _context;
    private readonly ILogger<EnrollmentService> _logger;

    public EnrollmentService(
        TmsDbContext context,
        ILogger<EnrollmentService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<EnrollmentResponseDto?> GetByIdAsync(
        int courseId,
        int id,
        CancellationToken ct)
    {
        return await _context.Enrollments
            .AsNoTracking()
            .Where(e => e.Id == id && e.CourseId == courseId)
            .Select(e => new EnrollmentResponseDto
            {
                Id = e.Id,
                CourseId = e.CourseId,
                StudentId = e.StudentId,
                Status = e.Status, // Status እዚህ ጋር ተጨምሯል
                EnrolledAt = e.EnrolledAt
            })
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IEnumerable<EnrollmentResponseDto>> GetByCourseAsync(
        int courseId,
        CancellationToken ct)
    {
        return await _context.Enrollments
            .AsNoTracking()
            .Where(e => e.CourseId == courseId)
            .Select(e => new EnrollmentResponseDto
            {
                Id = e.Id,
                CourseId = e.CourseId,
                StudentId = e.StudentId,
                Status = e.Status, // Status እዚህ ጋር ተጨምሯል
                EnrolledAt = e.EnrolledAt
            })
            .ToListAsync(ct);
    }

    public async Task<EnrollmentResponseDto> CreateAsync(
        int courseId,
        EnrollStudentRequest request,
        CancellationToken ct)
    {
        var enrollment = new Enrollment
        {
            CourseId = courseId,
            StudentId = request.StudentId,
            Status = "Pending", // በነባሪነት Pending መሆኑን ማረጋገጥ
            EnrolledAt = DateTime.UtcNow
        };

        _context.Enrollments.Add(enrollment);
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Student {StudentId} enrolled in Course {CourseId}",
            request.StudentId,
            courseId);

        return (await GetByIdAsync(
            courseId,
            enrollment.Id,
            ct))!;
    }

    // ==========================================
    // Approve & Reject Implementation
    // ==========================================

    public async Task<bool> ApproveAsync(int courseId, int id, CancellationToken ct)
    {
        var enrollment = await _context.Enrollments
            .FirstOrDefaultAsync(e => e.Id == id && e.CourseId == courseId, ct);

        if (enrollment == null)
        {
            _logger.LogWarning("Approve failed: Enrollment {EnrollmentId} not found in Course {CourseId}", id,
                courseId);
            return false;
        }

        enrollment.Status = "Approved";
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Enrollment {EnrollmentId} approved successfully.", id);
        return true;
    }

    public async Task<bool> RejectAsync(int courseId, int id, CancellationToken ct)
    {
        var enrollment = await _context.Enrollments
            .FirstOrDefaultAsync(e => e.Id == id && e.CourseId == courseId, ct);

        if (enrollment == null)
        {
            _logger.LogWarning("Reject failed: Enrollment {EnrollmentId} not found in Course {CourseId}", id, courseId);
            return false;
        }

        enrollment.Status = "Rejected";
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Enrollment {EnrollmentId} rejected successfully.", id);
        return true;
    }

    // ==========================================
    // Legacy / Alternative Methods (Safe Fallbacks)
    // ==========================================

    public async Task<EnrollmentResponseDto> EnrollAsync(int courseId, int studentId, CancellationToken ct)
    {
        return await CreateAsync(courseId, new EnrollStudentRequest { StudentId = studentId }, ct);
    }

    public async Task<bool> ApproveEnrollmentAsync(string id, CancellationToken ct)
    {
        if (int.TryParse(id, out int numericId))
        {
            var enrollment = await _context.Enrollments.FirstOrDefaultAsync(e => e.Id == numericId, ct);
            if (enrollment != null)
            {
                return await ApproveAsync(enrollment.CourseId, enrollment.Id, ct);
            }
        }

        return false;
    }

    public async Task<bool> RejectEnrollmentAsync(string id, CancellationToken ct)
    {
        if (int.TryParse(id, out int numericId))
        {
            var enrollment = await _context.Enrollments.FirstOrDefaultAsync(e => e.Id == numericId, ct);
            if (enrollment != null)
            {
                return await RejectAsync(enrollment.CourseId, enrollment.Id, ct);
            }
        }

        return false;
    }
}