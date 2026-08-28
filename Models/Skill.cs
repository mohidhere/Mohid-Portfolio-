using System.ComponentModel.DataAnnotations;

namespace MohidPortfolio.Models
{
	public class Skill
	{
		[Key]
		public int Id { get; set; }

		[Required]
		public string Name { get; set; } = string.Empty;

		[Range(0, 100)]
		public int Percentage { get; set; }
	}
}