using Microsoft.AspNetCore.Mvc;
using Moodly.Services;

namespace Moodly.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class QuizzesController : ControllerBase
    {
        private readonly MoodleService _moodleService;

        public QuizzesController(MoodleService moodleService)
        {
            _moodleService = moodleService;
        }

        /// <summary>
        /// Vraća sve kvizove/testove sa konkretnog kursa na Moodle-u (npr. courseId = 4).
        /// </summary>
        [HttpGet("course/{courseId}")]
        public async Task<IActionResult> GetQuizzesByCourse(int courseId)
        {
            var (quizzes, error) = await _moodleService.GetQuizzesByCourseAsync(courseId);

            if (quizzes == null)
            {
                return BadRequest(new { message = error });
            }

            return Ok(new
            {
                courseId = courseId,
                totalQuizzes = quizzes.Count,
                quizzes = quizzes
            });
        }
    }
}