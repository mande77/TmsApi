using NSubstitute;
using TmsApi.Application.Common;
using TmsApi.Application.Enrollments.Commands;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;

namespace TmsApi.Tests;

public class EnrollStudentHandlerTests
{
    // ── Helper: build a course with N enrollments ──────────────────────────
    private static Course MakeCourse(int capacity, int enrollmentCount) =>
        new()
        {
            Id = 1,
            Code = "CS-401",
            Title = "Advanced Web Dev",
            MaxCapacity = capacity,
            Enrollments = Enumerable.Range(1, enrollmentCount)
                .Select(i => new Enrollment { Id = i, CourseId = 1, Status = "Pending" })
                .ToList()
        };

    // ── Test 1: duplicate enrollment ───────────────────────────────────────

    [Fact]
    public async Task Handle_WhenAlreadyEnrolled_ReturnsDuplicateError()
    {
        // Arrange
        var enrollmentRepo = Substitute.For<IEnrollmentRepository>();
        var courseRepo     = Substitute.For<ICourseRepository>();

        courseRepo
            .GetByCodeAsync("CS-401", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Course?>(MakeCourse(capacity: 30, enrollmentCount: 5)));

        enrollmentRepo
            .ExistsAsync(99, "CS-401", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(true));

        var handler = new EnrollStudentHandler(enrollmentRepo, courseRepo);
        var command = new EnrollStudentCommand(StudentId: 99, CourseCode: "CS-401");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert: typed error — assert on machine-readable Code, not Message
        Assert.False(result.IsSuccess);
        Assert.Equal("already_enrolled", result.Error.Code);
        Assert.Equal(EnrollmentError.AlreadyEnrolled(99, "CS-401"), result.Error);

        // Duplicate branch must never write
        await enrollmentRepo
            .DidNotReceive()
            .AddAsync(Arg.Any<Enrollment>(), Arg.Any<CancellationToken>());
    }

    // ── Test 2: course full ────────────────────────────────────────────────

    [Fact]
    public async Task Handle_WhenCourseFull_ReturnsCapacityError()
    {
        // Arrange: course is at capacity (35/35)
        var enrollmentRepo = Substitute.For<IEnrollmentRepository>();
        var courseRepo     = Substitute.For<ICourseRepository>();

        courseRepo
            .GetByCodeAsync("CS-401", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Course?>(MakeCourse(capacity: 35, enrollmentCount: 35)));

        var handler = new EnrollStudentHandler(enrollmentRepo, courseRepo);
        var command = new EnrollStudentCommand(StudentId: 100, CourseCode: "CS-401");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("course_full", result.Error.Code);
        Assert.Equal(EnrollmentError.CourseFull("Advanced Web Dev", 35), result.Error);

        // Capacity branch must never write
        await enrollmentRepo
            .DidNotReceive()
            .AddAsync(Arg.Any<Enrollment>(), Arg.Any<CancellationToken>());
    }

    // ── Test 3: course not found ───────────────────────────────────────────

    [Fact]
    public async Task Handle_WhenCourseNotFound_ReturnsCourseNotFoundError()
    {
        // Arrange
        var enrollmentRepo = Substitute.For<IEnrollmentRepository>();
        var courseRepo     = Substitute.For<ICourseRepository>();

        courseRepo
            .GetByCodeAsync("ZZZ-999", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Course?>(null));

        var handler = new EnrollStudentHandler(enrollmentRepo, courseRepo);
        var command = new EnrollStudentCommand(StudentId: 1, CourseCode: "ZZZ-999");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("course_not_found", result.Error.Code);
        Assert.Equal(EnrollmentError.CourseNotFound("ZZZ-999"), result.Error);

        await enrollmentRepo
            .DidNotReceive()
            .AddAsync(Arg.Any<Enrollment>(), Arg.Any<CancellationToken>());
    }

    // ── Test 4: successful enrollment ─────────────────────────────────────

    [Fact]
    public async Task Handle_SuccessfulPath_AddsEnrollmentOnce()
    {
        // Arrange: course has room, student is not already enrolled
        var enrollmentRepo = Substitute.For<IEnrollmentRepository>();
        var courseRepo     = Substitute.For<ICourseRepository>();

        courseRepo
            .GetByCodeAsync("CS-401", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Course?>(MakeCourse(capacity: 35, enrollmentCount: 20)));

        enrollmentRepo
            .ExistsAsync(100, "CS-401", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(false));

        var handler = new EnrollStudentHandler(enrollmentRepo, courseRepo);
        var command = new EnrollStudentCommand(StudentId: 100, CourseCode: "CS-401");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert: typed success payload
        Assert.True(result.IsSuccess);
        Assert.Equal(100, result.Value.StudentId);
        Assert.Equal("CS-401", result.Value.CourseCode);

        // AddAsync called exactly once with the right student + course IDs
        await enrollmentRepo
            .Received(1)
            .AddAsync(
                Arg.Is<Enrollment>(e => e.StudentId == 100 && e.CourseId == 1),
                Arg.Any<CancellationToken>());
    }
}
