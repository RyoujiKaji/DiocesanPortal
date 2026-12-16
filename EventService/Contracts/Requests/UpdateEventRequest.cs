using EventService.Data.Models;

namespace EventService.Contracts.Requests
{
    public class UpdateEventRequest
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public DateTimeOffset? StartAt { get; set; }
        public DateTimeOffset? EndAt { get; set; }
        public EventFormat? Format { get; set; }
        public EventType? EventType { get; set; }
        public bool? RequireParticipantModeration { get; set; }
        public string? Location { get; set; }
        public int? ParticipantLimit { get; set; }
        public int? VolunteerLimit { get; set; }
        public bool? VolunteerRecruitmentOpen { get; set; }
    }
}