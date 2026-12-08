using System.ComponentModel.DataAnnotations;

namespace SmartQueue.Api.DTOs
{
    public class CreateCustomerRequest
    {
        [Required]
        [StringLength(100, ErrorMessage = "Name cannot be longer than 100 characters.")]
        [RegularExpression(@".*\S.*", ErrorMessage = "Name cannot be empty or whitespace.")]
        public string Name { get; set; } = string.Empty;
    }
}
