using MohidPortfolio.Models;
using System.Threading.Tasks;

namespace MohidPortfolio.Services
{
	public interface IEmailService
	{
		// Notifies the admin (you) that a new contact message arrived.
		Task SendContactNotificationAsync(ContactMessage message);
	}
}
