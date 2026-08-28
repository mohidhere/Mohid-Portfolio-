namespace MohidPortfolio.Models
{
	public class HomeViewModel
	{
		public ContactMessage ContactMessage { get; set; } = new ContactMessage();

		public List<Project> Projects { get; set; } = new List<Project>();

		public List<Skill> Skills { get; set; } = new List<Skill>();

		public List<Experience> Experiences { get; set; } = new List<Experience>();

		public List<Education> Educations { get; set; } = new List<Education>();

		public bool HasResume { get; set; } = false;
	}
}