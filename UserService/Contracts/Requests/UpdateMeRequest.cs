namespace UserService.Contracts.Requests
{
    public class UpdateMeRequest
    {
        public string? FullName { get; set; }
        public DateOnly? BirthDate { get; set; }
        public string? Phone { get; set; }
        public string? VkId { get; set; }
        public string? ParishOrSchool { get; set; }
        public string? DobroRuId { get; set; }
    }
}
