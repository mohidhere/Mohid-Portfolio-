using System.ComponentModel.DataAnnotations;

namespace MohidPortfolio.Models
{
	public class Admin
	{
		public int Id { get; set; }

		[Required]
		[StringLength(50, MinimumLength = 3)]
		public string Username { get; set; } = string.Empty;

		[Required]
		[StringLength(500)]
		public string PasswordHash { get; set; } = string.Empty;
	}
}