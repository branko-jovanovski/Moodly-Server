using System.Text.Json.Serialization;

namespace Moodly.Models
{
    public class MoodleRoleDto
    {
        [JsonPropertyName("roleid")]
        public int RoleId { get; set; }

        [JsonPropertyName("shortname")]
        public string ShortName { get; set; } = string.Empty;
    }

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

        [JsonPropertyName("roles")]
        public List<MoodleRoleDto> Roles { get; set; } = new();
    }
}