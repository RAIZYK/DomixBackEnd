using System.ComponentModel.DataAnnotations;

namespace IdentityService.DTOs
{
    public class EmailRequest
    {
        [Required(ErrorMessage = "Вкажіть електронну пошту.")]
        [EmailAddress(ErrorMessage = "Некоректна електронна пошта.")]
        [MaxLength(256, ErrorMessage = "Електронна пошта надто довга.")]
        public string Email { get; set; } = string.Empty;
    }
}