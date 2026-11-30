using KPI_course_work.Models;

namespace KPI_course_work.ViewModels
{
    // Модель для сторінки проходження тесту (без прапорців IsCorrect)
    public class TestRunViewModel
    {
        public int TestId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int TotalPoints { get; set; }
        public List<QuestionRunViewModel> Questions { get; set; } = [];
    }

    public class QuestionRunViewModel
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public QuestionType Type { get; set; }
        public int Points { get; set; }
        public List<AnswerOptionRunViewModel> Options { get; set; } = [];
    }

    public class AnswerOptionRunViewModel
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
    }
}