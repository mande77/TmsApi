namespace TmsApi.Infrastructure.Services;

public class CourseHasEnrollmentsException : Exception
{
    public CourseHasEnrollmentsException(string message) : base(message)
    {
    }

    public CourseHasEnrollmentsException(int courseId) 
        : base($"Cannot delete course with ID {courseId} because it has active enrollments.")
    {
    }
}