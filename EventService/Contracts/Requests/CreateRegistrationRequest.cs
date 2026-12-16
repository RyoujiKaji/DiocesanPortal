using System.ComponentModel.DataAnnotations;
using EventService.Data.Models;

namespace EventService.Contracts.Requests
{
    public class CreateRegistrationRequest
    {
        [Required]
        [MaxLength(36)]
        public string EventId { get; set; } = null!;

        [Required]
        public RegistrationRole Role { get; set; }
    }
}