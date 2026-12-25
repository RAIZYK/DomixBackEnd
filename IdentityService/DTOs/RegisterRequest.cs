using System.ComponentModel.DataAnnotations;

namespace IdentityService.DTOs
{
    public class RegisterRequest : EmailRequest
    {
        [Required(ErrorMessage = "Вкажіть ім’я.")]
        [MaxLength(100, ErrorMessage = "Ім’я надто довге.")]
        public string FirstName { get; set; } = string.Empty;
        [Required(ErrorMessage = "Вкажіть прізвище.")]
        [MaxLength(100, ErrorMessage = "Прізвище надто довге.")]
        public string LastName { get; set; } = string.Empty;
        [Required(ErrorMessage = "Вкажіть пароль.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Пароль має містити від 8 до 128 символів.")]
        public string Password { get; set; } = string.Empty;
    }
}