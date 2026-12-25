using System.ComponentModel.DataAnnotations;

namespace IdentityService.DTOs
{
    public class EmailCodeRequest : EmailRequest
    {
        [Required(ErrorMessage = "Введіть код підтвердження.")]
        [RegularExpression(@"^[0-9]{6}$", ErrorMessage = "Код має містити 6 цифр.")]
        public string Code { get; set; } = string.Empty;
    }
}