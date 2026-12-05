namespace Moodly.Models
{
    /// <summary>
    /// DTO model koji sistem LII-1 (geolokacija/QR/NFC) šalje našem sistemu (LE-2)
    /// kada potvrdi da se student fizički nalazi u učionici.
    /// </summary>
    public class PresenceNotificationDto
    {
        // Email studenta pomoću kog ga nalazimo na Moodle-u
        public string StudentEmail { get; set; } = "marko@uns.ac.rs";

        // Kod sesije koji je student skenirao na času
        public string LocationSessionCode { get; set; } = "SESIJA-01";

        // Metod verifikacije lokacije ("QR" ili "NFC")
        public string VerificationMethod { get; set; } = "QR";
    }
}