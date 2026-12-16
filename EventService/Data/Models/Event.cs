namespace EventService.Data.Models
{
    public enum EventFormat
    {
        Offline,
        Online
    }

    public enum EventType
    {
        Forum,
        CharityAction,
        Lecture,
        Pilgrimage,
        VolunteerCamp,
        Meeting
    }

    public class Event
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
        public DateTimeOffset UpdatedAt { get; set; }

        public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
    }
}