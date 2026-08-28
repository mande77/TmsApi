using TmsApi.Application.Grading;

namespace TmsApi.Tests;

public class GradingServiceTests
{
    // ── [Fact] ─────────────────────────────────────────────────────────────

    [Fact]
    public void CalculateLetterGrade_HighScore_ReturnsDistinction()
    {
        // Arrange
        var service = new GradingService();

        // Act
        var result = service.CalculateLetterGrade(score: 85m, maxScore: 100m);

        // Assert
        Assert.Equal(GradeLevel.Distinction, result);
    }

    [Fact]
    public void CalculateFromEnrollmentGrade_NullGrade_ReturnsInvalid()
    {
        var service = new GradingService();
        var result = service.CalculateFromEnrollmentGrade(null);
        Assert.Equal(GradeLevel.Invalid, result);
    }

    [Fact]
    public void CalculateFromEnrollmentGrade_75Percent_ReturnsDistinction()
    {
        var service = new GradingService();
        var result = service.CalculateFromEnrollmentGrade(75m);
        Assert.Equal(GradeLevel.Distinction, result);
    }

    [Fact]
    public void CalculateFromEnrollmentGrade_40Percent_ReturnsFail()
    {
        var service = new GradingService();
        var result = service.CalculateFromEnrollmentGrade(40m);
        Assert.Equal(GradeLevel.Fail, result);
    }

    // ── [Theory] boundaries ────────────────────────────────────────────────

    [Theory]
    [InlineData(0,   100, GradeLevel.Fail)]           // Boundary: zero score
    [InlineData(70,  100, GradeLevel.Distinction)]    // Boundary: at distinction threshold
    [InlineData(50,  100, GradeLevel.Pass)]           // Boundary: at pass threshold
    [InlineData(49,  100, GradeLevel.Fail)]           // Just below pass threshold
    [InlineData(69,  100, GradeLevel.Pass)]           // Just below distinction threshold
    [InlineData(100, 100, GradeLevel.Distinction)]    // Perfect score
    [InlineData(-1,  100, GradeLevel.Invalid)]        // Boundary: negative score
    [InlineData(101, 100, GradeLevel.Invalid)]        // Boundary: score exceeds max
    [InlineData(50,    0, GradeLevel.Invalid)]        // Boundary: zero max score (undefined %)
    [InlineData(0,    -1, GradeLevel.Invalid)]        // Boundary: negative max score
    public void CalculateLetterGrade_VariousInputs_ReturnsExpectedLevel(
        decimal score, decimal maxScore, GradeLevel expected)
    {
        var service = new GradingService();
        var result = service.CalculateLetterGrade(score, maxScore);
        Assert.Equal(expected, result);
    }

    // ── Threshold constant sanity checks ───────────────────────────────────

    [Fact]
    public void DistinctionThreshold_Is70()
    {
        Assert.Equal(70m, GradingService.DistinctionThreshold);
    }

    [Fact]
    public void PassThreshold_Is50()
    {
        Assert.Equal(50m, GradingService.PassThreshold);
    }
}
