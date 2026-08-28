namespace MohidPortfolio.Models
{
	public class EmailSettings
	{
		public string SmtpServer { get; set; } = string.Empty;

		public int SmtpPort { get; set; }

		public string SenderEmail { get; set; } = string.Empty;

		public string SenderPassword { get; set; } = string.Empty;

		public string SenderName { get; set; } = "Portfolio Website";

		// Where contact-form notifications should be delivered (your inbox)
		public string AdminEmail { get; set; } = string.Empty;
	}
}
