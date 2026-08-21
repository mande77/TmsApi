using TmsApi.Application.DTOs;

namespace TmsApi.Application.Interfaces;

public interface IEnrollmentService
{
    Task<EnrollmentResponseDto?> GetByIdAsync(
        int courseId,
        int id,
        CancellationToken ct);


    Task<IEnumerable<EnrollmentResponseDto>> GetByCourseAsync(
        int courseId,
        CancellationToken ct);


    Task<EnrollmentResponseDto> CreateAsync(
        int courseId,
        EnrollStudentRequest request,
        CancellationToken ct);


    Task<EnrollmentResponseDto> EnrollAsync(
        int courseId,
        int studentId,
        CancellationToken ct);
    Task<bool> RejectEnrollmentAsync(string id, CancellationToken ct);
    Task<bool> ApproveEnrollmentAsync(string id, CancellationToken ct);
    Task<bool> ApproveAsync(int courseId, int id, CancellationToken ct);
    Task<bool> RejectAsync(int courseId, int id, CancellationToken ct);
}