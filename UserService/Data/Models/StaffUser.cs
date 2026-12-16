namespace UserService.Data.Models
{
    public enum StaffStatus
    {
        Active = 1,
        OnLeave = 2,
        Archived = 3
    }

    public enum StaffPosition
    {
        DepartmentSecretary = 1,      // Секретарь отдела
        Employee = 2,                 // Сотрудник
        CoordinatorAssistant = 3,     // Помощник координатора
        DivisionCoordinator = 4       // Координатор подразделения
    }

    public class StaffUser : BaseUser
    {
        public StaffUser()
        {
            Role = RegisteredRole.Staff;
        }

        public StaffPosition Position { get; set; }
        public DateTimeOffset AppointedAt { get; set; }
        public string Department { get; set; } = null!;
        public StaffStatus Status { get; set; } = StaffStatus.Active;
    }
}
