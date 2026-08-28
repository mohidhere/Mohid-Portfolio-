using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using MohidPortfolio.Models;
using System;
using System.Threading.Tasks;

namespace MohidPortfolio.Services
{
	public class EmailService : IEmailService
	{
		private readonly EmailSettings _settings;
		private readonly ILogger<EmailService> _logger;

		public EmailService(
			IOptions<EmailSettings> settings,
			ILogger<EmailService> logger)
		{
			_settings = settings.Value;
			_logger = logger;
		}

		public async Task SendContactNotificationAsync(ContactMessage message)
		{
			// If email isn't configured yet, skip quietly instead of throwing.
			// The message is already saved to the database either way.
			if (string.IsNullOrWhiteSpace(_settings.SmtpServer) ||
				string.IsNullOrWhiteSpace(_settings.SenderEmail) ||
				string.IsNullOrWhiteSpace(_settings.AdminEmail))
			{
				_logger.LogWarning(
					"Email settings are not configured. Skipping contact notification email."
				);
				return;
			}

			try
			{
				var email = new MimeMessage();

				email.From.Add(
					new MailboxAddress(_settings.SenderName, _settings.SenderEmail)
				);

				email.To.Add(MailboxAddress.Parse(_settings.AdminEmail));

				// Let the admin reply directly to whoever submitted the form
				email.ReplyTo.Add(
					new MailboxAddress(message.Name, message.Email)
				);

				email.Subject = $"New Portfolio Contact: {message.Subject}";

				var bodyBuilder = new BodyBuilder
				{
					HtmlBody = $@"
						<h3>New message from your portfolio site</h3>
						<p><strong>Name:</strong> {System.Net.WebUtility.HtmlEncode(message.Name)}</p>
						<p><strong>Email:</strong> {System.Net.WebUtility.HtmlEncode(message.Email)}</p>
						<p><strong>Subject:</strong> {System.Net.WebUtility.HtmlEncode(message.Subject)}</p>
						<p><strong>Message:</strong></p>
						<p>{System.Net.WebUtility.HtmlEncode(message.Message).Replace("\n", "<br/>")}</p>
					",
					TextBody = $"Name: {message.Name}\nEmail: {message.Email}\nSubject: {message.Subject}\n\n{message.Message}"
				};

				email.Body = bodyBuilder.ToMessageBody();

				using var smtp = new SmtpClient();

				await smtp.ConnectAsync(
					_settings.SmtpServer,
					_settings.SmtpPort,
					SecureSocketOptions.StartTls
				);

				await smtp.AuthenticateAsync(
					_settings.SenderEmail,
					_settings.SenderPassword
				);

				await smtp.SendAsync(email);
				await smtp.DisconnectAsync(true);
			}
			catch (Exception ex)
			{
				// Never let an email failure break the contact form —
				// the message is already safely stored in the database.
				_logger.LogError(
					ex,
					"Failed to send contact notification email for message from {Email}",
					message.Email
				);
			}
		}
	}
}
