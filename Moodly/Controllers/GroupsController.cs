using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moodly.Data;
using Moodly.Models;
using Moodly.Services;

namespace Moodly.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GroupsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly MoodleService _moodleService;

        public GroupsController(AppDbContext db, MoodleService moodleService)
        {
            _db = db;
            _moodleService = moodleService;
        }

        /// <summary>
        /// 1. Vraća sve studente koji se trenutno nalaze u određenoj Moodle grupi (sa punim imenima i emailovima direktno sa Moodle-a!).
        /// </summary>
        [HttpGet("{groupId}/members")]
        public async Task<IActionResult> GetGroupMembers(int groupId)
        {
            var (userIds, error) = await _moodleService.GetGroupMemberIdsAsync(groupId);
            if (userIds == null)
            {
                return BadRequest(new { message = error });
            }

            var (students, usersError) = await _moodleService.GetUsersByIdsAsync(userIds);
            if (students == null)
            {
                return BadRequest(new { message = usersError });
            }

            return Ok(new
            {
                groupId = groupId,
                totalMembers = userIds.Count,
                students = students.Select(s => new
                {
                    moodleUserId = s.Id,
                    username = s.Username,
                    fullName = s.FullName,
                    email = s.Email
                })
            });
        }

        /// <summary>
        /// 2. Kreira novu grupu na Moodle kursu direktno iz našeg API-ja.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateGroup([FromBody] CreateGroupDto dto)
        {
            var (group, error) = await _moodleService.CreateGroupAsync(dto.CourseId, dto.Name, dto.Description);
            if (group == null)
            {
                return BadRequest(new { message = error });
            }

            return Ok(new
            {
                message = "Grupa je uspešno kreirana na Moodle-u!",
                group = group
            });
        }

        /// <summary>
        /// 3. Izbacuje studenta iz Moodle grupe (npr. groupId = 1, moodleUserId = 5).
        /// </summary>
        [HttpDelete("{groupId}/members/{moodleUserId}")]
        public async Task<IActionResult> RemoveMemberFromGroup(int groupId, int moodleUserId)
        {
            var (success, error) = await _moodleService.RemoveUserFromGroupAsync(moodleUserId, groupId);
            if (!success)
            {
                return BadRequest(new { message = error });
            }

            return Ok(new
            {
                message = $"Student (Moodle ID: {moodleUserId}) je uspešno izbačen iz grupe {groupId}."
            });
        }
    }
}