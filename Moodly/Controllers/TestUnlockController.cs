using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moodly.Data;
using Moodly.Models;
using Moodly.Services;

namespace Moodly.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestUnlockController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly MoodleService _moodleService;

        public TestUnlockController(AppDbContext db, MoodleService moodleService)
        {
            _db = db;
            _moodleService = moodleService;
        }

        /// <summary>
        /// 1. Profesor kreira novu aktivnu sesiju za otključavanje testa na času.
        /// </summary>
        [HttpPost("sessions")]
        public async Task<IActionResult> CreateSession([FromBody] CreateTestSessionDto dto)
        {
            var session = new TestSession
            {
                TestName = dto.TestName,
                LocationSessionCode = dto.LocationSessionCode,
                MoodleCourseId = dto.MoodleCourseId,
                MoodleUnlockGroupId = dto.MoodleUnlockGroupId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _db.TestSessions.Add(session);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = "Sesija testiranja je uspešno otvorena!",
                session
            });
        }

        /// <summary>
        /// 2. Profesor pregleda sve sesije i listu prisutnih studenata kojima je otključan test.
        /// </summary>
        [HttpGet("sessions")]
        public async Task<IActionResult> GetAllSessions()
        {
            var sessions = await _db.TestSessions
                .Include(s => s.UnlockedStudents)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return Ok(sessions);
        }

        /// <summary>
        /// 3. GLAVNI ENDPOINT (Za tim LII-1): Prima potvrdu o fizičkom prisustvu (QR/NFC) i otključava test na Moodle-u.
        /// </summary>
        [HttpPost("confirm-presence")]
        public async Task<IActionResult> ConfirmPresence([FromBody] PresenceNotificationDto request)
        {
            // Korak 1: Pronađi aktivnu sesiju u bazi na osnovu koda sa QR/NFC-a
            var session = await _db.TestSessions
                .Include(s => s.UnlockedStudents)
                .FirstOrDefaultAsync(s => s.LocationSessionCode == request.LocationSessionCode && s.IsActive);

            if (session == null)
            {
                return NotFound(new
                {
                    message = $"Nije pronađena aktivna sesija za kod '{request.LocationSessionCode}'. Profesor mora prvo da otvori sesiju."
                });
            }

            // Korak 2: Proveri da li je ovom studentu već otključan test na ovom času
            var existingAccess = session.UnlockedStudents
                .FirstOrDefault(u => u.StudentEmail.ToLower() == request.StudentEmail.ToLower() && u.IsUnlocked);

            if (existingAccess != null)
            {
                return Ok(new
                {
                    message = "Studentu je test već otključan!",
                    accessDetails = existingAccess
                });
            }

            // Korak 3: Pronađi studenta na Moodle-u preko njegovog email-a
            var (moodleUser, userError) = await _moodleService.GetUserByEmailAsync(request.StudentEmail);
            if (moodleUser == null)
            {
                return BadRequest(new { message = userError });
            }

            // Korak 4: Ubaci studenta u grupu na Moodle-u (čime mu se automatski otključava test!)
            var (unlockSuccess, groupError) = await _moodleService.AddUserToGroupAsync(moodleUser.Id, session.MoodleUnlockGroupId);
            if (!unlockSuccess)
            {
                return BadRequest(new { message = groupError });
            }

            // Korak 5: Sačuvaj evidenciju u našoj SQLite bazi podataka
            var accessRecord = new StudentTestAccess
            {
                TestSessionId = session.Id,
                StudentEmail = moodleUser.Email,
                StudentFullName = moodleUser.FullName,
                MoodleUserId = moodleUser.Id,
                VerificationMethod = request.VerificationMethod,
                UnlockedAt = DateTime.UtcNow,
                IsUnlocked = true
            };

            _db.StudentTestAccesses.Add(accessRecord);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = $"Prisustvo potvrđeno ({request.VerificationMethod})! Test '{session.TestName}' je uspešno otključan na Moodle-u za studenta {moodleUser.FullName}.",
                accessDetails = accessRecord
            });
        }

        /// <summary>
        /// 4. Profesor zatvara sesiju na kraju časa (onemogućava dalje otključavanje).
        /// </summary>
        [HttpPost("sessions/{id}/close")]
        public async Task<IActionResult> CloseSession(int id)
        {
            var session = await _db.TestSessions
                .Include(s => s.UnlockedStudents)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (session == null)
            {
                return NotFound(new { message = "Sesija nije pronađena." });
            }

            session.IsActive = false;
            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = $"Sesija za test '{session.TestName}' je zatvorena. Ukupno studenata kojima je otključan test: {session.UnlockedStudents.Count}."
            });
        }
    }
}