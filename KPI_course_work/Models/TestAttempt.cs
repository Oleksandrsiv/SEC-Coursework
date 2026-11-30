using System.ComponentModel.DataAnnotations;

namespace KPI_course_work.Models
{
    public class TestAttempt
    {
        public int Id { get; set; }

        public int TestId { get; set; }
        public Test? Test { get; set; }

        [Required(ErrorMessage = "Введіть ім'я та прізвище")]
        [StringLength(100)]
        public string StudentName { get; set; } = string.Empty;

        public double Score { get; set; }
        public double MaxScore { get; set; }
        public double Percentage { get; set; }
        public bool IsPassed { get; set; }
        public DateTime CompletedAt { get; set; } = DateTime.Now;
    }
}