using System.Text;

namespace EventService.Services
{
    public static class SlugGenerator
    {
        private static readonly Dictionary<char, string> Translit = new()
        {
            ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['д'] = "d", ['е'] = "e",
            ['ё'] = "e", ['ж'] = "zh", ['з'] = "z", ['и'] = "i", ['й'] = "y", ['к'] = "k",
            ['л'] = "l", ['м'] = "m", ['н'] = "n", ['о'] = "o", ['п'] = "p", ['р'] = "r",
            ['с'] = "s", ['т'] = "t", ['у'] = "u", ['ф'] = "f", ['х'] = "h", ['ц'] = "ts",
            ['ч'] = "ch", ['ш'] = "sh", ['щ'] = "sch", ['ъ'] = "", ['ы'] = "y", ['ь'] = "",
            ['э'] = "e", ['ю'] = "yu", ['я'] = "ya"
        };

        /// <summary>
        /// Превращает название в слаг 
        /// Для пустой — «event»
        /// </summary>
        public static string Slugify(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return "event";
            }

            // Приводим к нижнему регистру и строим строку посимвольно
            var lower = title.ToLowerInvariant();
            var builder = new StringBuilder(lower.Length);

            foreach (var ch in lower)
            {
                if (Translit.TryGetValue(ch, out var mapped))
                {
                    builder.Append(mapped);
                }
                else if (ch is >= 'a' and <= 'z' or >= '0' and <= '9')
                {
                    builder.Append(ch);
                }
                else
                {
                    builder.Append('-');
                }
            }

            // Схлопываем повторяющиеся или пустые разделители
            var slug = string.Join("-", builder.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
            return slug.Length == 0 ? "event" : slug;
        }

        /// <summary>
        /// Возвращает базовый слаг, если свободен, иначе первый свободный вариант вида «base-1», «base-2», ...
        /// </summary>
        public static string WithUniqueSuffix(string baseSlug, IEnumerable<string> existingSlugs)
        {
            var existing = existingSlugs.ToHashSet(StringComparer.Ordinal);
            if (!existing.Contains(baseSlug))
            {
                return baseSlug;
            }

            // Базовый слаг занят — ищем следующий свободный суффикс
            for (var i = 1; ; i++)
            {
                var candidate = $"{baseSlug}-{i}";
                if (!existing.Contains(candidate))
                {
                    return candidate;
                }
            }
        }
    }
}