using System.ComponentModel.DataAnnotations;

namespace IdentityService.DTOs
{
    public class UpdateProfileRequest
    {
        [Required(ErrorMessage = "Вкажіть ім’я.")]
        [MaxLength(100, ErrorMessage = "Ім’я надто довге.")]
        public string FirstName { get; set; } = string.Empty;
        [Required(ErrorMessage = "Вкажіть прізвище.")]
        [MaxLength(100, ErrorMessage = "Прізвище надто довге.")]
        public string LastName { get; set; } = string.Empty;
        [Phone(ErrorMessage = "Некоректний номер телефону.")]
        [MaxLength(32, ErrorMessage = "Номер телефону надто довгий.")]
        public string? PhoneNumber { get; set; }
    }
}