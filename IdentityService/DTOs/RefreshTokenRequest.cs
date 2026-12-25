using System.ComponentModel.DataAnnotations;

namespace IdentityService.DTOs
{
    public class RefreshTokenRequest
    {
        [Required(ErrorMessage = "Токен оновлення є обов’язковим.")]
        [MaxLength(256, ErrorMessage = "Некоректний токен оновлення.")]
        public string RefreshToken { get; set; } = string.Empty;
    }
}