using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace MohidPortfolio.Models
{
	public class ProjectViewModel
	{
		public int Id { get; set; }
		[Required]
		public string Title { get; set; } = string.Empty;

		[Required]
		public string Category { get; set; } = string.Empty;

		[Required]
		public string Description { get; set; } = string.Empty;

		// Multiple Images
		public List<IFormFile> Images { get; set; } = new();

		public string? GithubUrl { get; set; }

		public string? LiveUrl { get; set; }

		public bool IsFeatured { get; set; }

		public int DisplayOrder { get; set; }
	}
}