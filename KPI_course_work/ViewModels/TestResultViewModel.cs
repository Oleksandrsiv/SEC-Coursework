using KPI_course_work.Models;
using KPI_course_work.Services;

namespace KPI_course_work.ViewModels
{
    // Модель для сторінки результатів після завершення тесту
    public class TestResultViewModel
    {
        public int TestId { get; set; }
        public string TestTitle { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public bool ShowAnswersAtEnd { get; set; }
        public TestResult Result { get; set; } = new();
        public List<QuestionReviewViewModel> QuestionReviews { get; set; } = [];
    }

    public class QuestionReviewViewModel
    {
        public string QuestionText { get; set; } = string.Empty;
        public QuestionType Type { get; set; }
        public int Points { get; set; }
        public bool WasAnswered { get; set; }
        public List<OptionReviewViewModel> Options { get; set; } = [];
    }

    public class OptionReviewViewModel
    {
        public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
        public bool IsSelected { get; set; }
    }
}