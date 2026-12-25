using System.ComponentModel.DataAnnotations;

namespace IdentityService.DTOs
{
    public class LoginRequest : EmailRequest
    {
        [Required(ErrorMessage = "Вкажіть пароль.")]
        [MaxLength(128, ErrorMessage = "Пароль надто довгий.")]
        public string Password { get; set; } = string.Empty;
    }
}