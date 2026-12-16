using System.ComponentModel.DataAnnotations;
using EventService.Data.Models;

namespace EventService.Contracts.Requests
{
    public class CreateEventRequest
    {
        [Required, MaxLength(200)]
        public string Title { get; set; } = null!;

        [Required, MaxLength(4000)]
        public string Description { get; set; } = null!;

        public DateTimeOffset? StartAt { get; set; }

        public DateTimeOffset? EndAt { get; set; }

        public EventFormat? Format { get; set; }

        public EventType? EventType { get; set; }

        public bool RequireParticipantModeration { get; set; }

        [Required, MaxLength(500)]
        public string Location { get; set; } = null!;

        [Range(0, int.MaxValue)]
        public int ParticipantLimit { get; set; }

        [Range(0, int.MaxValue)]
        public int VolunteerLimit { get; set; }

        public bool VolunteerRecruitmentOpen { get; set; }
    }
}