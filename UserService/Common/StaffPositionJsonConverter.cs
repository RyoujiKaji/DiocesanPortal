using System.Text.Json;
using System.Text.Json.Serialization;
using UserService.Data.Models;

namespace UserService.Common
{
    public class StaffPositionJsonConverter : JsonConverter<StaffPosition>
    {
        private static readonly Dictionary<StaffPosition, string> ToRussian = new()
        {
            [StaffPosition.DepartmentSecretary] = "Секретарь отдела",
            [StaffPosition.Employee] = "Сотрудник",
            [StaffPosition.CoordinatorAssistant] = "Помощник координатора",
            [StaffPosition.DivisionCoordinator] = "Координатор подразделения",
        };

        private static readonly Dictionary<string, StaffPosition> FromRussian = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Секретарь отдела"] = StaffPosition.DepartmentSecretary,
            ["Сотрудник"] = StaffPosition.Employee,
            ["Помощник координатора"] = StaffPosition.CoordinatorAssistant,
            ["Координатор подразделения"] = StaffPosition.DivisionCoordinator,
        };

        public override StaffPosition Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = reader.GetString();
            if (value != null && FromRussian.TryGetValue(value, out var position))
            {
                return position;
            }

            throw new JsonException($"Unknown staff position: {value}");
        }

        public override void Write(Utf8JsonWriter writer, StaffPosition value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(ToRussian[value]);
        }
    }
}
