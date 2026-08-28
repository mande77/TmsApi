using System.Net;
using System.Net.Http.Json;

namespace TmsApi.Tests;

public class CoursesApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CoursesApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    // ── GET /api/v1/courses ─────────────────────────────────────────────────

    [Fact]
    public async Task GetCourses_ReturnsOkAndPagedJson()
    {
        // Act — V1 URL (flat items envelope)
        var response = await _client.GetAsync("/api/v1/courses?page=1&pageSize=10");

        // Assert
        response.EnsureSuccessStatusCode();

        var page = await response.Content.ReadFromJsonAsync<PagedCoursesJson>();
        Assert.NotNull(page);
        Assert.NotNull(page!.Items);
    }

    // ── POST /api/courses — invalid code returns 400 ────────────────────────

    [Fact]
    public async Task CreateCourse_InvalidCode_ReturnsValidationError()
    {
        // Act — empty code violates [Required] + regex
        var response = await _client.PostAsJsonAsync("/api/courses", new
        {
            code        = "",
            title       = "Intro to TMS Security",
            maxCapacity = 30
        });

        // Assert — 400 Bad Request or 422 Unprocessable Entity
        Assert.True(
            response.StatusCode is HttpStatusCode.BadRequest
                               or HttpStatusCode.UnprocessableEntity,
            $"Expected 400 or 422 but got {response.StatusCode}");
    }

    // ── POST /api/courses — duplicate code returns 409 ──────────────────────

    [Fact]
    public async Task CreateCourse_DuplicateCode_ReturnsConflict()
    {
        // Arrange — create a course first
        await _client.PostAsJsonAsync("/api/courses", new
        {
            code        = "TST-101",
            title       = "Test Course One",
            maxCapacity = 20
        });

        // Act — post the same code again
        var response = await _client.PostAsJsonAsync("/api/courses", new
        {
            code        = "TST-101",
            title       = "Test Course Duplicate",
            maxCapacity = 25
        });

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ── GET /api/courses/9999 — not found returns 404 ───────────────────────

    [Fact]
    public async Task GetCourseById_NotFound_Returns404()
    {
        var response = await _client.GetAsync("/api/courses/9999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ── Private JSON projection types ───────────────────────────────────────

    private sealed class PagedCoursesJson
    {
        public List<CourseRowJson> Items     { get; set; } = [];
        public int                TotalCount { get; set; }
        public int                Page       { get; set; }
        public int                PageSize   { get; set; }
    }

    private sealed class CourseRowJson
    {
        public int    Id              { get; set; }
        public string Code            { get; set; } = "";
        public string Title           { get; set; } = "";
        public int    MaxCapacity     { get; set; }
        public int    EnrollmentCount { get; set; }
    }
}
