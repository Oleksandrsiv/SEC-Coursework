using System.ComponentModel.DataAnnotations;

namespace KPI_course_work.Models
{
    public class Author
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Введіть логін")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Логін має містити від 3 до 50 символів")]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public List<Test> Tests { get; set; } = [];
    }
}