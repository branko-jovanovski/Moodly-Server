using System.Text.Json.Serialization;

namespace Moodly.Models
{
    /// <summary>
    /// Čuva podatak o svakom pojedinačnom studentu kome je potvrđeno fizičko prisustvo
    /// i kome je otključan test na Moodle-u.
    /// </summary>
    public class StudentTestAccess
    {
        public int Id { get; set; }

        // Veza ka sesiji testiranja
        public int TestSessionId { get; set; }

        // Email studenta koji je stigao od tima LII-1
        public string StudentEmail { get; set; } = string.Empty;

        // Ime i prezime studenta (ovo automatski povlačimo sa Moodle-a!)
        public string StudentFullName { get; set; } = string.Empty;

        // Njegov interni ID na Moodle-u
        public int MoodleUserId { get; set; }

        // Način na koji je tim LII-1 potvrdio prisustvo ("QR" ili "NFC")
        public string VerificationMethod { get; set; } = "QR";

        // Tačno vreme kada je test otključan
        public DateTime UnlockedAt { get; set; } = DateTime.UtcNow;

        // Da li je test trenutno otključan na Moodle-u
        public bool IsUnlocked { get; set; } = true;
    }
}