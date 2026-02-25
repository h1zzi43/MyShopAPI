using System.ComponentModel.DataAnnotations;

namespace MyShopAPI.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100)]
        [EmailAddress]
        public string? Email { get; set; }

        [Range(1, 120)]
        public int Age { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Навигационное свойство для связи с логами
        public virtual ICollection<UserLog> UserLogs { get; set; } = new List<UserLog>();
    }
}