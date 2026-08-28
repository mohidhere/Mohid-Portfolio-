using System.ComponentModel.DataAnnotations;

namespace MohidPortfolio.Models
{
	public class ContactMessage
	{
		[Key]
		public int Id { get; set; }

		[Required(ErrorMessage = "Name is required")]
		[StringLength(
			100,
			MinimumLength = 2,
			ErrorMessage = "Name must be between 2 and 100 characters."
		)]
		public string Name { get; set; } = string.Empty;

		[Required(ErrorMessage = "Email is required")]
		[EmailAddress(ErrorMessage = "Please enter a valid email")]
		[RegularExpression(
			@"^[^@\s]+@[^@\s]+\.[^@\s]+$",
			ErrorMessage = "Please enter a valid email address (e.g. name@example.com)."
		)]
		[StringLength(
			254,
			ErrorMessage = "Email cannot exceed 254 characters."
		)]
		public string Email { get; set; } = string.Empty;

		[Required(ErrorMessage = "Subject is required")]
		[StringLength(
			150,
			MinimumLength = 2,
			ErrorMessage = "Subject must be between 2 and 150 characters."
		)]
		public string Subject { get; set; } = string.Empty;

		[Required(ErrorMessage = "Message is required")]
		[StringLength(
			5000,
			MinimumLength = 5,
			ErrorMessage = "Message must be between 5 and 5000 characters."
		)]
		public string Message { get; set; } = string.Empty;

		// New: message creation timestamp (UTC)
		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

		// New: read/unread flag (default false -> unread)
		public bool IsRead { get; set; } = false;

		// New: reply status flag (default false -> not replied)
		public bool IsReplied { get; set; } = false;
	}
}