using System.ComponentModel.DataAnnotations;

namespace KPI_course_work.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Введіть логін")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Логін має містити від 3 до 50 символів")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Введіть пароль")]
        [MinLength(6, ErrorMessage = "Пароль має містити щонайменше 6 символів")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Підтвердіть пароль")]
        [Compare(nameof(Password), ErrorMessage = "Паролі не співпадають")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}   