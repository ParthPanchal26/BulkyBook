using System.ComponentModel.DataAnnotations;

namespace BulkyBook.Models
{
    public class Category
    {
        //[Key]
        public int Id { get; set; }
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(0, 100, ErrorMessage = "Display order can only between 0 & 100!!")]
        public int DisplayOrder { get; set; }
    }
}
