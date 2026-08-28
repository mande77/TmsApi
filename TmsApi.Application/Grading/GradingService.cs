namespace TmsApi.Application.Grading;

public class GradingService
{
    public const decimal DistinctionThreshold = 70m;
    public const decimal PassThreshold = 50m;

    /// <summary>
    /// Maps a raw score against a maximum score to a GradeLevel.
    /// Consumes M5's Assessment.MaxScore and Enrollment.Grade decimal values.
    /// </summary>
    public GradeLevel CalculateLetterGrade(decimal score, decimal maxScore)
    {
        if (maxScore <= 0m || score < 0m || score > maxScore)
            return GradeLevel.Invalid;

        var pct = score / maxScore * 100m;

        return pct >= DistinctionThreshold ? GradeLevel.Distinction
             : pct >= PassThreshold        ? GradeLevel.Pass
                                           : GradeLevel.Fail;
    }

    /// <summary>
    /// Maps an Enrollment.Grade percentage directly to a GradeLevel.
    /// Enrollment.Grade is nullable per the M5 entity; null => Invalid.
    /// </summary>
    public GradeLevel CalculateFromEnrollmentGrade(decimal? enrollmentGradePercent)
    {
        if (enrollmentGradePercent is null)
            return GradeLevel.Invalid;

        return CalculateLetterGrade(enrollmentGradePercent.Value, maxScore: 100m);
    }
}
