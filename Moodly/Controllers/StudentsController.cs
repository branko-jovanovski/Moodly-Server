using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moodly.Data;
using Moodly.Models;
using Moodly.Services;

namespace Moodly.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StudentsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly MoodleService _moodleService;

        public StudentsController(AppDbContext db, MoodleService moodleService)
        {
            _db = db;
            _moodleService = moodleService;
        }

        /// <summary>
        /// 1. SAM povlači sve studente sa celog Moodle-a (bez guest i admin), sinhronizuje bazu i prikazuje ih.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAllStudents()
        {
            // courseId = 1 u Moodle-u sadrži sve korisnike na sajtu; onlyStudentRole = false jer izbacujemo guest/admin
            var (moodleUsers, error) = await _moodleService.GetStudentsByCourseAsync(1, onlyStudentRole: false);

            if (moodleUsers == null)
            {
                return BadRequest(new { message = error });
            }

            // Sinhronizuj sa našom lokalnom SQLite bazom (dodaj nove ako ne postoje)
            foreach (var mUser in moodleUsers)
            {
                var existing = await _db.Students.FirstOrDefaultAsync(s => s.MoodleUserId == mUser.Id);
                if (existing == null)
                {
                    _db.Students.Add(new Student
                    {
                        MoodleUserId = mUser.Id,
                        Username = mUser.Username,
                        FullName = mUser.FullName,
                        Email = mUser.Email
                    });
                }
            }
            await _db.SaveChangesAsync();

            var students = await _db.Students.ToListAsync();
            return Ok(students);
        }

        /// <summary>
        /// 2. Vraća SAMO studente (uloga 'student') koji su upisani na konkretan KURS (npr. courseId = 2).
        /// </summary>
        [HttpGet("course/{courseId}")]
        public async Task<IActionResult> GetStudentsByCourse(int courseId = 2)
        {
            var (courseStudents, error) = await _moodleService.GetStudentsByCourseAsync(courseId, onlyStudentRole: true);

            if (courseStudents == null)
            {
                return BadRequest(new { message = error });
            }

            return Ok(new
            {
                courseId = courseId,
                totalStudents = courseStudents.Count,
                students = courseStudents.Select(s => new
                {
                    moodleUserId = s.Id,
                    username = s.Username,
                    fullName = s.FullName,
                    email = s.Email
                })
            });
        }
    }
}