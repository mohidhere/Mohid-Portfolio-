namespace MohidPortfolio.Models
{
	public class DashboardViewModel
	{
		public int TotalMessages { get; set; }

		public int TotalProjects { get; set; }

		public int TotalSkills { get; set; }

		public int TotalExperiences { get; set; }

		public int TotalEducations { get; set; }

		public bool HasResume { get; set; }

		public DateTime? ResumeLastUpdated { get; set; }

		// Additional dashboard stats
		public int FeaturedProjects { get; set; }

		public int UnreadMessages { get; set; }

		public int MessagesThisWeek { get; set; }

		public int MessagesThisMonth { get; set; }

		public int ProjectsThisMonth { get; set; }

		// Recent lists
		public List<ContactMessage> RecentMessages { get; set; } = new();

		public List<Project> RecentProjects { get; set; } = new();
	}
}