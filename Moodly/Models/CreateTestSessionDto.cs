namespace Moodly.Models
{
    /// <summary>
    /// DTO model koji profesor šalje kada želi da otvori novu sesiju za otključavanje testa.
    /// </summary>
    public class CreateTestSessionDto
    {
        public string TestName { get; set; } = "Kviz 1 - Samo za prisutne";
        public string LocationSessionCode { get; set; } = "SESIJA-01";
        public int MoodleCourseId { get; set; } = 2;
        public int MoodleUnlockGroupId { get; set; } = 1;
    }
}