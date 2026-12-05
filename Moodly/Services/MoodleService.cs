using System.Text.Json;
using Moodly.Models;

namespace Moodly.Services
{
    public class MoodleService
    {
        private readonly HttpClient _httpClient;
        private readonly string _moodleUrl;
        private readonly string _moodleToken;

        public MoodleService(HttpClient httpClient)
        {
            _httpClient = httpClient;
            _moodleUrl = Environment.GetEnvironmentVariable("MOODLE_API_URL") ?? "";
            _moodleToken = Environment.GetEnvironmentVariable("MOODLE_TOKEN") ?? "";
        }

        /// <summary>
        /// 1. Pronalazi studenta na Moodle-u pomoću email adrese i vraća njegove podatke (ID, ime i prezime).
        /// </summary>
        public async Task<(MoodleUserDto? user, string? error)> GetUserByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(_moodleUrl) || string.IsNullOrWhiteSpace(_moodleToken))
            {
                return (null, "MOODLE_API_URL ili MOODLE_TOKEN nisu podešeni u .env fajlu!");
            }

            var parameters = new Dictionary<string, string>
            {
                { "wstoken", _moodleToken },
                { "wsfunction", "core_user_get_users_by_field" },
                { "moodlewsrestformat", "json" },
                { "field", "email" },
                { "values[0]", email }
            };

            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_moodleUrl, content);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            // Provera da li je Moodle vratio grešku (npr. loš token ili nedostaje dozvola za funkciju)
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("message", out var msg))
            {
                return (null, $"Moodle API greška: {msg.GetString()}");
            }

            // Ako je Moodle vratio listu korisnika, uzimamo prvog
            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
            {
                var users = JsonSerializer.Deserialize<List<MoodleUserDto>>(jsonResponse);
                return (users?.FirstOrDefault(), null);
            }

            return (null, $"Student sa email adresom '{email}' nije pronađen na Moodle-u.");
        }

        /// <summary>
        /// 2. Dodaje studenta u Moodle grupu za prisutne (čime mu se otključava test).
        /// </summary>
        public async Task<(bool isSuccess, string? error)> AddUserToGroupAsync(int moodleUserId, int moodleGroupId)
        {
            var parameters = new Dictionary<string, string>
            {
                { "wstoken", _moodleToken },
                { "wsfunction", "core_group_add_group_members" },
                { "moodlewsrestformat", "json" },
                { "members[0][groupid]", moodleGroupId.ToString() },
                { "members[0][userid]", moodleUserId.ToString() }
            };

            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_moodleUrl, content);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            if (jsonResponse == "null" || !jsonResponse.Contains("exception"))
            {
                return (true, null);
            }

            return (false, $"Greška pri dodavanju u Moodle grupu: {jsonResponse}");
        }

        /// <summary>
        /// 3. Uklanja studenta iz Moodle grupe (koristi se kada profesor zatvori test na kraju časa).
        /// </summary>
        public async Task<(bool isSuccess, string? error)> RemoveUserFromGroupAsync(int moodleUserId, int moodleGroupId)
        {
            var parameters = new Dictionary<string, string>
            {
                { "wstoken", _moodleToken },
                { "wsfunction", "core_group_delete_group_members" },
                { "moodlewsrestformat", "json" },
                { "members[0][groupid]", moodleGroupId.ToString() },
                { "members[0][userid]", moodleUserId.ToString() }
            };

            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_moodleUrl, content);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            if (jsonResponse == "null" || !jsonResponse.Contains("exception"))
            {
                return (true, null);
            }

            return (false, $"Greška pri uklanjanju iz Moodle grupe: {jsonResponse}");
        }
    }
}