using System.ComponentModel.DataAnnotations;

namespace MohidPortfolio.Models
{
	public class Project
	{
		[Key]
		public int Id { get; set; }

		[Required]
		public required string Title { get; set; }

		[Required]
		public required string Category { get; set; }

		[Required]
		public required string Description { get; set; }

		public string? GithubUrl { get; set; }

		public string? LiveUrl { get; set; }

		public ICollection<ProjectImage> Images { get; set; } = new List<ProjectImage>();

		public bool IsFeatured { get; set; }

		public int DisplayOrder { get; set; }

		// New: creation timestamp (UTC)
		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	}
}