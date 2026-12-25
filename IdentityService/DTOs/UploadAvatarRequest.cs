using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace IdentityService.DTOs
{
    public class UploadAvatarRequest
    {
        [Required(ErrorMessage = "Оберіть зображення.")]
        public IFormFile Avatar { get; set; } = null!;
    }
}