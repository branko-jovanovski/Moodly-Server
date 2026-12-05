using System.Text.Json.Serialization;

namespace Moodly.Models
{
    /// <summary>
    /// Model za čitanje JSON odgovora koji vraća Moodle Web Service (core_user_get_users_by_field).
    /// </summary>
    public class MoodleUserDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;

        [JsonPropertyName("fullname")]
        public string FullName { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;
    }
}