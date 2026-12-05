using Microsoft.AspNetCore.Mvc;
using Moodly.Services;

namespace Moodly.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CoursesController : ControllerBase
    {
        private readonly MoodleService _moodleService;

        public CoursesController(MoodleService moodleService)
        {
            _moodleService = moodleService;
        }

        /// <summary>
        /// 1. Vraća sve kurseve koji postoje na Moodle-u (sa pravim ID-jem i šifrom kursa).
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAllCourses()
        {
            var (courses, error) = await _moodleService.GetAllCoursesAsync();
            if (courses == null)
            {
                return BadRequest(new { message = error });
            }

            return Ok(courses);
        }

        /// <summary>
        /// 2. Vraća sve grupe koje postoje na konkretnom kursu (npr. courseId = 4).
        /// </summary>
        [HttpGet("{courseId}/groups")]
        public async Task<IActionResult> GetCourseGroups(int courseId)
        {
            var (groups, error) = await _moodleService.GetGroupsByCourseAsync(courseId);
            if (groups == null)
            {
                return BadRequest(new { message = error });
            }

            return Ok(groups);
        }
    }
}