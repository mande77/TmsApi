namespace TmsApi.Domain.Entities
{
    public class Course
    {
        public int Id { get; set; }
        public required string Code { get; set; }
        public required string Title { get; set; }
        public int MaxCapacity { get; set; }

        /// <summary>
        /// The Identity user ID of the instructor who owns this course.
        /// Used by CourseInstructorHandler for resource-based authorization.
        /// </summary>
        public string? InstructorId { get; set; }

        public ICollection<Enrollment> Enrollments { get; set; } = [];
        public ICollection<Assessment> Assessments { get; set; } = new List<Assessment>();
        public ICollection<Certificate> Certificates { get; set; } = new List<Certificate>();
    }
}