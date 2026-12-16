using EventService.Data.Models;

namespace EventService.Contracts.Responses
{
    public class EventDto
    {
        public string Id { get; set; } = null!;
        public string Slug { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public DateTimeOffset StartAt { get; set; }
        public DateTimeOffset EndAt { get; set; }
        public EventFormat Format { get; set; }
        public EventType EventType { get; set; }
        public bool RequireParticipantModeration { get; set; }
        public string Location { get; set; } = null!;
        public int ParticipantLimit { get; set; }
        public int VolunteerLimit { get; set; }
        public bool VolunteerRecruitmentOpen { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }

    public class PublicEventDto : EventDto
    {
        public SeatsLeftDto SeatsLeft { get; set; } = new();
    }

    public class SeatsLeftDto
    {
        public int Participants { get; set; }
        public int Volunteers { get; set; }
    }
}