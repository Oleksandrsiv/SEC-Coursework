using KPI_course_work.Models;

namespace KPI_course_work.ViewModels
{
    public class TestAttemptsViewModel
    {
        public int TestId { get; set; }
        public string TestTitle { get; set; } = string.Empty;
        public List<TestAttempt> Attempts { get; set; } = [];

        public int TotalAttempts => Attempts.Count;
        public int PassedCount => Attempts.Count(a => a.IsPassed);
        public double AveragePercentage => Attempts.Count == 0
            ? 0
            : Math.Round(Attempts.Average(a => a.Percentage), 1);
    }
}