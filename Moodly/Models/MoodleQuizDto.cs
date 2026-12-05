using System.Text.Json.Serialization;

namespace Moodly.Models
{
    public class MoodleQuizDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("course")]
        public int CourseId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        // Vreme otvaranja i zatvaranja (u Unix sekundama, 0 ako nije ograničeno)
        [JsonPropertyName("timeopen")]
        public long TimeOpen { get; set; }

        [JsonPropertyName("timeclose")]
        public long TimeClose { get; set; }

        // Vremensko ograničenje u sekundama (npr. 900 = 15 minuta)
        [JsonPropertyName("timelimit")]
        public int TimeLimitSeconds { get; set; }
    }
}