using System.ComponentModel.DataAnnotations;

namespace MohidPortfolio.Models
{
	public class Education
	{
		[Key]
		public int Id { get; set; }

		[Required]
		public string Degree { get; set; } = string.Empty;

		[Required]
		public string Institution { get; set; } = string.Empty;

		[Required]
		public string Duration { get; set; } = string.Empty;

		public string Description { get; set; } = string.Empty;
	}
}