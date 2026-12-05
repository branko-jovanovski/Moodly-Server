using System.ComponentModel.DataAnnotations;

namespace Moodly.Models
{
    public class CreateGroupDto
    {
        [Range(1, int.MaxValue)]
        public int CourseId { get; set; } = 4;

        [Required]
        public string Name { get; set; } = "Prisutni - Test 2";

        public string Description { get; set; } = "Grupa za prisutne studente na testu";
    }
}