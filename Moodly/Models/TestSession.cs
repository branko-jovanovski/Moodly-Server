namespace Moodly.Models
{
    /// <summary>
    /// Predstavlja aktivnu sesiju testiranja na času koju otvara profesor.
    /// Povezuje kod lokacije (iz sistema LII-1) sa grupom koja otključava test na Moodle-u.
    /// </summary>
    public class TestSession
    {
        public int Id { get; set; }

        // Naziv testa (npr. "Kolokvijum 1 - Tehnologije za podršku učenju")
        public string TestName { get; set; } = string.Empty;

        // Jedinstveni kod časa/lokacije koji tim LII-1 stavlja u QR kod ili NFC tag (npr. "TPU-PREDAVANJE-1")
        public string LocationSessionCode { get; set; } = string.Empty;

        // ID kursa na Moodle-u
        public int MoodleCourseId { get; set; }

        // ID grupe na Moodle-u (npr. 1) u koju ubacujemo prisutne studente da bi im se otključao test
        public int MoodleUnlockGroupId { get; set; }

        // Da li je sesija trenutno otvorena za otključavanje testa
        public bool IsActive { get; set; } = true;

        // Vreme kada je profesor otvorio sesiju
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Lista svih studenata kojima je otključan test u okviru ove sesije
        public List<StudentTestAccess> UnlockedStudents { get; set; } = new();
    }
}