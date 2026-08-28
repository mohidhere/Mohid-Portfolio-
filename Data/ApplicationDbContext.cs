using Microsoft.EntityFrameworkCore;
using MohidPortfolio.Models;

namespace MohidPortfolio.Data
{
	public class ApplicationDbContext : DbContext
	{
		public ApplicationDbContext(
			DbContextOptions<ApplicationDbContext> options)
			: base(options)
		{
		}

		public DbSet<ContactMessage> ContactMessages { get; set; }

		public DbSet<Project> Projects { get; set; }

		public DbSet<ProjectImage> ProjectImages { get; set; }

		public DbSet<Admin> Admins { get; set; }

		public DbSet<Skill> Skills { get; set; }

		public DbSet<Experience> Experiences { get; set; }

		public DbSet<Education> Educations { get; set; }


		protected override void OnModelCreating(
			ModelBuilder modelBuilder)
		{
			base.OnModelCreating(modelBuilder);


			// =========================
			// PROJECT → PROJECT IMAGES
			// =========================

			modelBuilder.Entity<ProjectImage>()
				.HasOne(x => x.Project)
				.WithMany(x => x.Images)
				.HasForeignKey(x => x.ProjectId)
				.OnDelete(DeleteBehavior.Cascade);


			// =========================
			// CONTACT MESSAGE
			// =========================

			modelBuilder.Entity<ContactMessage>()
				.Property(x => x.Name)
				.HasMaxLength(100)
				.IsRequired();

			modelBuilder.Entity<ContactMessage>()
				.Property(x => x.Email)
				.HasMaxLength(254)
				.IsRequired();

			modelBuilder.Entity<ContactMessage>()
				.Property(x => x.Subject)
				.HasMaxLength(150)
				.IsRequired();

			modelBuilder.Entity<ContactMessage>()
				.Property(x => x.Message)
				.HasMaxLength(5000)
				.IsRequired();


			// =========================
			// PROJECT
			// =========================

			modelBuilder.Entity<Project>()
				.Property(x => x.Title)
				.HasMaxLength(200)
				.IsRequired();

			modelBuilder.Entity<Project>()
				.Property(x => x.Category)
				.HasMaxLength(100)
				.IsRequired();

			modelBuilder.Entity<Project>()
				.Property(x => x.Description)
				.HasMaxLength(5000)
				.IsRequired();

			modelBuilder.Entity<Project>()
				.Property(x => x.GithubUrl)
				.HasMaxLength(500);

			modelBuilder.Entity<Project>()
				.Property(x => x.LiveUrl)
				.HasMaxLength(500);


			// =========================
			// PROJECT IMAGE
			// =========================

			modelBuilder.Entity<ProjectImage>()
				.Property(x => x.ImagePath)
				.HasMaxLength(500)
				.IsRequired();
		}
	}
}