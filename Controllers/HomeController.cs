using MohidPortfolio.Data;
using MohidPortfolio.Models;
using MohidPortfolio.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Threading.Tasks;

namespace MohidPortfolio.Controllers
{
	public class HomeController : Controller
	{
		private readonly ILogger<HomeController> _logger;
		private readonly ApplicationDbContext _context;
		private readonly IEmailService _emailService;
		private readonly IWebHostEnvironment _environment;

		public HomeController(
			ILogger<HomeController> logger,
			ApplicationDbContext context,
			IEmailService emailService,
			IWebHostEnvironment environment)
		{
			_logger = logger;
			_context = context;
			_emailService = emailService;
			_environment = environment;
		}

		// =========================
		// PUBLIC HOME
		// =========================

		public IActionResult Index()
		{
			var model = new HomeViewModel();

			PopulateHomeData(model);

			return View(model);
		}

		// Loads Projects, Skills, Experiences and Educations onto the given model.
		// Shared by Index() and Contact() so the homepage never renders
		// with these sections empty.
		private void PopulateHomeData(HomeViewModel model)
		{
			// Projects:
			// 1. Featured projects first
			// 2. DisplayOrder controls their position
			// 3. Id provides stable ordering when DisplayOrder is equal
			model.Projects = _context.Projects
				.Include(p => p.Images)
				.OrderByDescending(p => p.IsFeatured)
				.ThenBy(p => p.DisplayOrder)
				.ThenBy(p => p.Id)
				.ToList();

			// Skills
			model.Skills = _context.Skills
				.OrderByDescending(x => x.Percentage)
				.ToList();

			// Experience
			model.Experiences = _context.Experiences
				.OrderByDescending(x => x.Id)
				.ToList();

			// Education
			model.Educations = _context.Educations
				.OrderByDescending(x => x.Id)
				.ToList();

			// Resume / CV availability
			string uploadFolder = Path.Combine(
				_environment.WebRootPath,
				"uploads",
				"cv"
			);

			model.HasResume =
				Directory.Exists(uploadFolder) &&
				Directory.GetFiles(uploadFolder, "*.pdf").Any();
		}


		// =========================
		// PROJECT DETAILS
		// =========================

		public IActionResult ProjectDetails(int id)
		{
			var project = _context.Projects
				.Include(x => x.Images)
				.FirstOrDefault(x => x.Id == id);

			if (project == null)
			{
				return RedirectToAction(nameof(Index));
			}

			return View(project);
		}


		// =========================
		// PRIVACY
		// =========================

		public IActionResult Privacy()
		{
			return View();
		}


		// =========================
		// RESUME / CV DOWNLOAD (Public)
		// =========================

		[HttpGet]
		public IActionResult DownloadResume()
		{
			string uploadFolder = Path.Combine(
				_environment.WebRootPath,
				"uploads",
				"cv"
			);

			if (!Directory.Exists(uploadFolder))
			{
				return NotFound("CV is not available.");
			}

			var cvFile = Directory
				.GetFiles(uploadFolder, "*.pdf")
				.FirstOrDefault();

			if (cvFile == null || !System.IO.File.Exists(cvFile))
			{
				return NotFound("CV is not available.");
			}

			byte[] fileBytes = System.IO.File.ReadAllBytes(cvFile);

			return File(
				fileBytes,
				"application/pdf",
				"Muhammad-Mohid-Khan-CV.pdf"
			);
		}


		// =========================
		// ERROR
		// =========================

		[ResponseCache(
			Duration = 0,
			Location = ResponseCacheLocation.None,
			NoStore = true)]
		public IActionResult Error()
		{
			return View(
				new ErrorViewModel
				{
					RequestId =
						Activity.Current?.Id
						?? HttpContext.TraceIdentifier
				});
		}


		// =========================
		// CONTACT
		// =========================

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Contact(HomeViewModel model)
		{
			if (!ModelState.IsValid)
			{
				// Re-populate Projects/Skills/Experiences/Educations so the
				// homepage doesn't render empty when contact validation fails.
				PopulateHomeData(model);

				return View("Index", model);
			}

			try
			{
				_context.ContactMessages.Add(
					model.ContactMessage);

				_context.SaveChanges();

				// Notify the admin by email. If this fails, the message
				// is still safely stored in the database — it will not
				// break the user's submission.
				await _emailService.SendContactNotificationAsync(
					model.ContactMessage);

				TempData["Success"] =
					"Your message has been sent successfully.";

				return RedirectToAction(nameof(Index));
			}
			catch (Exception ex)
			{
				_logger.LogError(
					ex,
					"Error while saving contact message."
				);

				ModelState.AddModelError(
					"",
					"Something went wrong while sending your message. Please try again."
				);

				PopulateHomeData(model);

				return View("Index", model);
			}
		}
	}
}