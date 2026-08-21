namespace TmsApi.Application.Hubs
{
    public interface ITmsHubClient
    {
        Task ReceiveTranscriptReady(string reportId, string downloadUrl);
        Task ReceiveCourseUpdate(string courseCode, string status);
        Task ReceiveGradePosted(string studentId, string courseCode, decimal grade);

        // አዲስ የተጨመረ: Enrollment status ለሁሉም Connected clients በreal-time ስርጭት ለማድረግ
        Task ReceiveEnrollmentStatusUpdated(string enrollmentId, string status);
    }
}