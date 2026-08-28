using System.ComponentModel.DataAnnotations;

namespace MohidPortfolio.Models
{
	public class Experience
	{
		[Key]
		public int Id { get; set; }

		[Required]
		public string CompanyName { get; set; } = string.Empty;

		[Required]
		public string JobTitle { get; set; } = string.Empty;

		[Required]
		public string StartDate { get; set; } = string.Empty;

		public string? EndDate { get; set; }

		public bool IsCurrent { get; set; }

		[Required]
		public string Description { get; set; } = string.Empty;
	}
}