using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EventService.Data
{
    public static class SnakeCaseEnumConverter
    {
        public static string ToSnake<T>(T value) where T : struct, Enum =>
            JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());

        public static T FromSnake<T>(string value) where T : struct, Enum
        {
            foreach (var name in Enum.GetNames<T>())
            {
                if (string.Equals(JsonNamingPolicy.SnakeCaseLower.ConvertName(name), value, StringComparison.Ordinal))
                {
                    return Enum.Parse<T>(name);
                }
            }

            throw new InvalidOperationException($"Unknown {typeof(T).Name} value '{value}'.");
        }

        public static ValueConverter<T, string> For<T>() where T : struct, Enum =>
            new(
                value => ToSnake(value),
                value => FromSnake<T>(value));
    }
}