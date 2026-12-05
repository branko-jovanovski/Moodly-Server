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

        /// <summary>
        /// Vraća sve studente koji su upisani na konkretan kurs u Moodle-u (npr. courseId = 2).
        /// </summary>
        public async Task<(List<MoodleUserDto>? users, string? error)> GetStudentsByCourseAsync(int courseId, bool onlyStudentRole = true)
        {
            var parameters = new Dictionary<string, string>
            {
                { "wstoken", _moodleToken },
                { "wsfunction", "core_enrol_get_enrolled_users" },
                { "moodlewsrestformat", "json" },
                { "courseid", courseId.ToString() }
            };

            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_moodleUrl, content);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("message", out var msg))
            {
                return (null, $"Moodle API greška: {msg.GetString()}");
            }

            if (root.ValueKind == JsonValueKind.Array)
            {
                var allUsers = JsonSerializer.Deserialize<List<MoodleUserDto>>(jsonResponse) ?? new();

                // 1. Izbacujemo Moodle sistemske naloge (guest, admin) i čistimo razmake iz imena
                var filtered = allUsers
                    .Where(u => u.Username != "guest" && u.Username != "admin")
                    .ToList();

                // 2. Ako tražimo konkretan kurs (npr. courseId = 2), uzimamo SAMO ulogu "student" (bez profesora/admina)
                if (onlyStudentRole)
                {
                    filtered = filtered
                        .Where(u => u.Roles.Any(r => r.ShortName == "student"))
                        .ToList();
                }

                // Očisti višak razmaka u imenu (npr. "Test  " -> "Test")
                foreach (var u in filtered)
                {
                    u.FullName = u.FullName.Trim();
                }

                return (filtered, null);
            }

            return (null, "Nisu pronađeni studenti.");
        }

        /// <summary>
        /// Vraća sve kurseve sa Moodle-a (izbacuje sistemsku početnu stranicu sajta sa ID = 1).
        /// </summary>
        public async Task<(List<MoodleCourseDto>? courses, string? error)> GetAllCoursesAsync()
        {
            var parameters = new Dictionary<string, string>
            {
                { "wstoken", _moodleToken },
                { "wsfunction", "core_course_get_courses" },
                { "moodlewsrestformat", "json" }
            };

            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_moodleUrl, content);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("message", out var msg))
            {
                return (null, $"Moodle API greška: {msg.GetString()}");
            }

            if (root.ValueKind == JsonValueKind.Array)
            {
                var courses = JsonSerializer.Deserialize<List<MoodleCourseDto>>(jsonResponse) ?? new();
                // Izbacujemo ID = 1 jer je to glavna stranica Moodle sajta, a ne pravi kurs
                var realCourses = courses.Where(c => c.Id != 1).ToList();
                return (realCourses, null);
            }

            return (null, "Nisu pronađeni kursevi.");
        }

        /// <summary>
        /// Vraća sve grupe koje postoje na konkretnom kursu (npr. courseId = 4).
        /// </summary>
        public async Task<(List<MoodleGroupDto>? groups, string? error)> GetGroupsByCourseAsync(int courseId)
        {
            var parameters = new Dictionary<string, string>
            {
                { "wstoken", _moodleToken },
                { "wsfunction", "core_group_get_course_groups" },
                { "moodlewsrestformat", "json" },
                { "courseid", courseId.ToString() }
            };

            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_moodleUrl, content);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("message", out var msg))
            {
                return (null, $"Moodle API greška: {msg.GetString()}");
            }

            if (root.ValueKind == JsonValueKind.Array)
            {
                var groups = JsonSerializer.Deserialize<List<MoodleGroupDto>>(jsonResponse) ?? new();
                return (groups, null);
            }

            return (null, "Nisu pronađene grupe na ovom kursu.");
        }

        /// <summary>
        /// Vraća sve kvizove (testove) koji postoje na konkretnom Moodle kursu (npr. courseId = 4).
        /// </summary>
        public async Task<(List<MoodleQuizDto>? quizzes, string? error)> GetQuizzesByCourseAsync(int courseId)
        {
            var parameters = new Dictionary<string, string>
            {
                { "wstoken", _moodleToken },
                { "wsfunction", "mod_quiz_get_quizzes_by_courses" },
                { "moodlewsrestformat", "json" },
                { "courseids[0]", courseId.ToString() }
            };

            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_moodleUrl, content);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("message", out var msg))
            {
                return (null, $"Moodle API greška: {msg.GetString()}");
            }

            // Moodle za ovu funkciju vraća objekat koji unutra ima niz "quizzes"
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("quizzes", out var quizzesElement))
            {
                var quizzes = JsonSerializer.Deserialize<List<MoodleQuizDto>>(quizzesElement.GetRawText()) ?? new();
                return (quizzes, null);
            }

            return (null, "Nisu pronađeni kvizovi na ovom kursu.");
        }

        /// <summary>
        /// Kreira novu grupu direktno na Moodle kursu.
        /// </summary>
        public async Task<(MoodleGroupDto? group, string? error)> CreateGroupAsync(int courseId, string name, string description)
        {
            var parameters = new Dictionary<string, string>
            {
                { "wstoken", _moodleToken },
                { "wsfunction", "core_group_create_groups" },
                { "moodlewsrestformat", "json" },
                { "groups[0][courseid]", courseId.ToString() },
                { "groups[0][name]", name },
                { "groups[0][description]", description }
            };

            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_moodleUrl, content);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("message", out var msg))
            {
                return (null, $"Moodle API greška: {msg.GetString()}");
            }

            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
            {
                var groups = JsonSerializer.Deserialize<List<MoodleGroupDto>>(jsonResponse);
                return (groups?.FirstOrDefault(), null);
            }

            return (null, "Greška prilikom kreiranja grupe na Moodle-u.");
        }

        /// <summary>
        /// Vraća listu Moodle User ID-jeva svih studenata koji su trenutno članovi te grupe.
        /// </summary>
        public async Task<(List<int>? userIds, string? error)> GetGroupMemberIdsAsync(int groupId)
        {
            var parameters = new Dictionary<string, string>
            {
                { "wstoken", _moodleToken },
                { "wsfunction", "core_group_get_group_members" },
                { "moodlewsrestformat", "json" },
                { "groupids[0]", groupId.ToString() }
            };

            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_moodleUrl, content);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("message", out var msg))
            {
                return (null, $"Moodle API greška: {msg.GetString()}");
            }

            // Moodle vraća: [ { "groupid": 1, "userids": [4, 5] } ]
            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
            {
                var userIdsElement = root[0].GetProperty("userids");
                var ids = JsonSerializer.Deserialize<List<int>>(userIdsElement.GetRawText()) ?? new();
                return (ids, null);
            }

            return (null, "Grupa nije pronađena.");
        }


        /// <summary>
        /// Vraća pune podatke o studentima sa Moodle-a na osnovu liste njihovih Moodle ID-jeva (npr. [4, 5]).
        /// </summary>
        public async Task<(List<MoodleUserDto>? users, string? error)> GetUsersByIdsAsync(List<int> userIds)
        {
            if (userIds == null || userIds.Count == 0)
            {
                return (new List<MoodleUserDto>(), null);
            }

            var parameters = new Dictionary<string, string>
            {
                { "wstoken", _moodleToken },
                { "wsfunction", "core_user_get_users_by_field" },
                { "moodlewsrestformat", "json" },
                { "field", "id" }
            };

            for (int i = 0; i < userIds.Count; i++)
            {
                parameters.Add($"values[{i}]", userIds[i].ToString());
            }

            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_moodleUrl, content);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("message", out var msg))
            {
                return (null, $"Moodle API greška: {msg.GetString()}");
            }

            if (root.ValueKind == JsonValueKind.Array)
            {
                var users = JsonSerializer.Deserialize<List<MoodleUserDto>>(jsonResponse) ?? new();
                foreach (var u in users)
                {
                    u.FullName = u.FullName.Trim();
                }
                return (users, null);
            }

            return (new List<MoodleUserDto>(), null);
        }
    }

}