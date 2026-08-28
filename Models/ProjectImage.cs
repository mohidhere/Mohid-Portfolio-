using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MohidPortfolio.Models
{
	public class ProjectImage
	{
		[Key]
		public int Id { get; set; }

		[Required]
		public int ProjectId { get; set; }

		[ForeignKey("ProjectId")]
		public Project? Project { get; set; }

		[Required]
		public string ImagePath { get; set; } = string.Empty;

		public bool IsCoverImage { get; set; }
	}
}