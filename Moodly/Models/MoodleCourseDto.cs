using System.Text.Json.Serialization;

namespace Moodly.Models
{
    public class MoodleCourseDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("shortname")]
        public string ShortName { get; set; } = string.Empty;

        [JsonPropertyName("fullname")]
        public string FullName { get; set; } = string.Empty;

        // Ovo je ona tvoja šifra "1234" koju si upisao kao Course ID number!
        [JsonPropertyName("idnumber")]
        public string IdNumber { get; set; } = string.Empty;
    }

    public class MoodleGroupDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("courseid")]
        public int CourseId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}