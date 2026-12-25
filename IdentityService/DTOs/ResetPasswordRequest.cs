using System.ComponentModel.DataAnnotations;

namespace IdentityService.DTOs
{
    public class ResetPasswordRequest : EmailCodeRequest
    {
        [Required(ErrorMessage = "Вкажіть новий пароль.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Пароль має містити від 8 до 128 символів.")]
        public string NewPassword { get; set; } = string.Empty;
    }
}