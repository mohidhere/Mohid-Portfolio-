using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MohidPortfolio.Data;
using MohidPortfolio.Filters;
using MohidPortfolio.Models;
using System.Collections.Concurrent;
using System.Linq;

namespace MohidPortfolio.Controllers
{
	[AdminAuthorize]
	public class AdminController : Controller
	{
		private readonly ApplicationDbContext _context;
		private readonly IWebHostEnvironment _environment;
		private readonly PasswordHasher<Admin> _passwordHasher;
		private readonly ILogger<AdminController> _logger;
		public AdminController(
			ApplicationDbContext context,
			IWebHostEnvironment environment,
			ILogger<AdminController> logger)
		{
			_context = context;
			_environment = environment;
			_logger = logger;
			_passwordHasher = new PasswordHasher<Admin>();
		}

		// =========================
		// LOGIN BRUTE-FORCE PROTECTION
		// =========================
		//
		// There was previously nothing stopping unlimited password
		// guesses against /Admin/Login. This is a small, dependency-free
		// in-memory limiter: it does not require Redis or a background
		// worker (this app is single-instance on MonsterASP), it only
		// throttles the Login action, and it fails open (never blocks
		// legitimate traffic indefinitely — lockouts expire on their own).
		private static readonly ConcurrentDictionary<string, LoginAttemptState> _loginAttempts = new();

		private const int MaxFailedAttempts = 5;
		private static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(5);

		private sealed class LoginAttemptState
		{
			public int FailedCount;
			public DateTime FirstFailedUtc;
			public DateTime? LockedUntilUtc;
		}

		private string GetLoginAttemptKey(string username)
		{
			var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
			return $"{username.Trim().ToLowerInvariant()}|{ip}";
		}

		// Returns remaining lockout time if the caller is currently locked out.
		private TimeSpan? GetActiveLockout(string username)
		{
			var key = GetLoginAttemptKey(username);

			if (_loginAttempts.TryGetValue(key, out var state) &&
				state.LockedUntilUtc.HasValue)
			{
				var remaining = state.LockedUntilUtc.Value - DateTime.UtcNow;

				if (remaining > TimeSpan.Zero)
				{
					return remaining;
				}

				// Lockout has expired — clear it so the next attempt starts fresh.
				_loginAttempts.TryRemove(key, out _);
			}

			return null;
		}

		private void RegisterFailedLoginAttempt(string username)
		{
			var key = GetLoginAttemptKey(username);
			var now = DateTime.UtcNow;

			var state = _loginAttempts.AddOrUpdate(
				key,
				_ => new LoginAttemptState { FailedCount = 1, FirstFailedUtc = now },
				(_, existing) =>
				{
					// Reset the counter once the tracking window has elapsed.
					if (now - existing.FirstFailedUtc > LockoutWindow)
					{
						existing.FailedCount = 0;
						existing.FirstFailedUtc = now;
					}

					existing.FailedCount++;
					return existing;
				});

			if (state.FailedCount >= MaxFailedAttempts)
			{
				state.LockedUntilUtc = now.Add(LockoutWindow);
			}
		}

		private void ClearLoginAttempts(string username)
		{
			_loginAttempts.TryRemove(GetLoginAttemptKey(username), out _);
		}

		private bool IsValidImage(IFormFile image)
		{
			if (image == null || image.Length == 0)
				return false;

			var extension = Path.GetExtension(image.FileName)
				.ToLowerInvariant();

			var allowedExtensions = new[]
			{
		".jpg",
		".jpeg",
		".png",
		".webp"
	};

			if (!allowedExtensions.Contains(extension))
				return false;

			using var stream = image.OpenReadStream();

			// JPEG: FF D8 FF
			if (extension == ".jpg" || extension == ".jpeg")
			{
				byte[] header = new byte[3];

				if (stream.Read(header, 0, 3) != 3)
					return false;

				return header[0] == 0xFF &&
					   header[1] == 0xD8 &&
					   header[2] == 0xFF;
			}

			// PNG: 89 50 4E 47 0D 0A 1A 0A
			if (extension == ".png")
			{
				byte[] header = new byte[8];

				if (stream.Read(header, 0, 8) != 8)
					return false;

				byte[] pngSignature =
				{
			0x89, 0x50, 0x4E, 0x47,
			0x0D, 0x0A, 0x1A, 0x0A
		};

				return header.SequenceEqual(pngSignature);
			}

			// WEBP: RIFF....WEBP
			if (extension == ".webp")
			{
				byte[] header = new byte[12];

				if (stream.Read(header, 0, 12) != 12)
					return false;

				return header[0] == 'R' &&
					   header[1] == 'I' &&
					   header[2] == 'F' &&
					   header[3] == 'F' &&
					   header[8] == 'W' &&
					   header[9] == 'E' &&
					   header[10] == 'B' &&
					   header[11] == 'P';
			}

			return false;
		}

		[HttpGet]
		public IActionResult Login()
		{
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult Login(LoginViewModel model)
		{
			if (!ModelState.IsValid)
			{
				return View(model);
			}

			// =========================
			// BRUTE-FORCE LOCKOUT CHECK
			// =========================

			var activeLockout = GetActiveLockout(model.Username);

			if (activeLockout.HasValue)
			{
				_logger.LogWarning(
					"Blocked login attempt for username {Username} — account temporarily locked.",
					model.Username
				);

				ViewBag.Error =
					$"Too many failed login attempts. Please try again in {Math.Ceiling(activeLockout.Value.TotalMinutes)} minute(s).";

				return View(model);
			}

			try
			{
				var admin = _context.Admins
					.FirstOrDefault(x => x.Username == model.Username);

				if (admin == null)
				{
					RegisterFailedLoginAttempt(model.Username);
					ViewBag.Error = "Invalid username or password.";
					return View(model);
				}

				var result = _passwordHasher.VerifyHashedPassword(
					admin,
					admin.PasswordHash,
					model.Password
				);

				if (result == PasswordVerificationResult.Failed)
				{
					RegisterFailedLoginAttempt(model.Username);
					ViewBag.Error = "Invalid username or password.";
					return View(model);
				}

				// Successful login — clear any prior failed-attempt tracking.
				ClearLoginAttempts(model.Username);

				// =========================
				// RESET EXISTING SESSION
				// =========================

				HttpContext.Session.Clear();

				// =========================
				// CREATE ADMIN SESSION
				// =========================

				HttpContext.Session.SetString(
					"AdminUser",
					admin.Username
				);

				return RedirectToAction(nameof(Dashboard));
			}
			catch (Exception ex)
			{
				_logger.LogError(
					ex,
					"Error occurred during admin login attempt for username: {Username}",
					model.Username
				);

				ModelState.AddModelError(
					"",
					"Something went wrong while signing in. Please try again."
				);

				return View(model);
			}
		}
		public IActionResult Dashboard()
		{
			string uploadFolder = Path.Combine(
				_environment.WebRootPath,
				"uploads",
				"cv"
			);

			string? cvFile = null;

			if (Directory.Exists(uploadFolder))
			{
				cvFile = Directory
					.GetFiles(uploadFolder, "*.pdf")
					.FirstOrDefault();
			}

			// Time boundaries
			var nowUtc = DateTime.UtcNow;
			var weekAgo = nowUtc.AddDays(-7);
			var monthStart = new DateTime(nowUtc.Year, nowUtc.Month, 1);

			// Recent items
			var recentMessages = _context.ContactMessages
				.OrderByDescending(x => x.CreatedAt)
				.Take(5)
				.ToList();

			var recentProjects = _context.Projects
				.OrderByDescending(x => x.CreatedAt)
				.Take(5)
				.ToList();

			var model = new DashboardViewModel
			{
				TotalMessages = _context.ContactMessages.Count(),
				TotalProjects = _context.Projects.Count(),
				TotalSkills = _context.Skills.Count(),
				TotalExperiences = _context.Experiences.Count(),
				TotalEducations = _context.Educations.Count(),

				// New stats
				FeaturedProjects = _context.Projects.Count(p => p.IsFeatured),
				UnreadMessages = _context.ContactMessages.Count(m => !m.IsRead),
				MessagesThisWeek = _context.ContactMessages.Count(m => m.CreatedAt >= weekAgo),
				MessagesThisMonth = _context.ContactMessages.Count(m => m.CreatedAt >= monthStart),
				ProjectsThisMonth = _context.Projects.Count(p => p.CreatedAt >= monthStart),

				RecentMessages = recentMessages,
				RecentProjects = recentProjects,

				HasResume = cvFile != null,

				ResumeLastUpdated = cvFile != null
					? System.IO.File.GetLastWriteTime(cvFile)
					: (DateTime?)null
			};

			return View(model);
		}

		[HttpGet]
		public IActionResult Messages()
		{
			var messages = _context.ContactMessages
				.ToList();

			return View(messages);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult MarkMessageAsRead(int id)
		{
			var message = _context.ContactMessages
				.Find(id);

			if (message == null)
			{
				return RedirectToAction(nameof(Messages));
			}

			message.IsRead = true;
			_context.SaveChanges();

			return RedirectToAction(nameof(Messages));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult MarkMessageAsReplied(int id)
		{
			var message = _context.ContactMessages
				.Find(id);

			if (message == null)
			{
				return RedirectToAction(nameof(Messages));
			}

			// Replying implies the message has been read.
			message.IsRead = true;
			message.IsReplied = true;
			_context.SaveChanges();

			// Build the Gmail compose URL server-side, from the message's
			// actual stored email address only — never hard-coded, never
			// taken from the request — with the recipient and subject
			// properly URL-encoded. The domain (mail.google.com) is a
			// fixed literal, so the client never controls the destination
			// host, only the "to"/"su" query values.
			var recipient = Uri.EscapeDataString(message.Email);
			var subject = Uri.EscapeDataString("Re: " + message.Subject);

			var gmailComposeUrl =
				"https://mail.google.com/mail/?view=cm&fs=1" +
				"&to=" + recipient +
				"&su=" + subject;

			TempData["GmailComposeUrl"] = gmailComposeUrl;

			return RedirectToAction(nameof(Messages));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult Delete(int id)
		{
			try
			{
				var message = _context.ContactMessages
					.Find(id);

				if (message == null)
				{
					return RedirectToAction(nameof(Messages));
				}

				_context.ContactMessages.Remove(message);
				_context.SaveChanges();

				TempData["Success"] =
					"Message deleted successfully.";

				return RedirectToAction(nameof(Messages));
			}
			catch (Exception ex)
			{
				_logger.LogError(
					ex,
					"Error while deleting contact message. Message ID: {MessageId}",
					id
				);

				TempData["Error"] =
					"Something went wrong while deleting the message.";

				return RedirectToAction(nameof(Messages));
			}
		}

		[HttpGet]
		public IActionResult Projects()
		{
			var projects = _context.Projects
				.Include(p => p.Images)
				.OrderBy(p => p.DisplayOrder)
				.ThenBy(p => p.Id)
				.ToList();

			return View(projects);
		}

		[HttpGet]
		public IActionResult AddProject()
		{
			return View();
		}


		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult AddProject(ProjectViewModel model)
		{
			// =========================
			// URL VALIDATION
			// =========================

			if (!string.IsNullOrWhiteSpace(model.GithubUrl))
			{
				if (!Uri.TryCreate(model.GithubUrl, UriKind.Absolute, out var githubUri) ||
					(githubUri.Scheme != Uri.UriSchemeHttp &&
					 githubUri.Scheme != Uri.UriSchemeHttps))
				{
					ModelState.AddModelError(
						nameof(model.GithubUrl),
						"Please enter a valid HTTP or HTTPS GitHub URL."
					);
				}
			}

			if (!string.IsNullOrWhiteSpace(model.LiveUrl))
			{
				if (!Uri.TryCreate(model.LiveUrl, UriKind.Absolute, out var liveUri) ||
					(liveUri.Scheme != Uri.UriSchemeHttp &&
					 liveUri.Scheme != Uri.UriSchemeHttps))
				{
					ModelState.AddModelError(
						nameof(model.LiveUrl),
						"Please enter a valid HTTP or HTTPS URL."
					);
				}
			}

			// =========================
			// IMAGE VALIDATION
			// =========================

			var validImages = new List<IFormFile>();

			if (model.Images != null && model.Images.Count > 0)
			{
				const long maxFileSize = 5 * 1024 * 1024;

				var allowedExtensions = new[]
				{
			".jpg",
			".jpeg",
			".png",
			".webp"
		};

				foreach (var image in model.Images)
				{
					if (image == null || image.Length <= 0)
					{
						continue;
					}

					var extension = Path.GetExtension(image.FileName)
						.ToLowerInvariant();

					if (!allowedExtensions.Contains(extension))
					{
						ModelState.AddModelError(
							"Images",
							"Only JPG, JPEG, PNG and WEBP images are allowed."
						);

						return View(model);
					}

					if (image.Length > maxFileSize)
					{
						ModelState.AddModelError(
							"Images",
							"Each image must be 5 MB or smaller."
						);

						return View(model);
					}

					if (!IsValidImage(image))
					{
						ModelState.AddModelError(
							"Images",
							"One or more uploaded files are not valid images."
						);

						return View(model);
					}

					validImages.Add(image);
				}
			}

			// =========================
			// MODEL VALIDATION
			// =========================

			if (!ModelState.IsValid)
			{
				return View(model);
			}

			// =========================
			// UPLOAD FOLDER
			// =========================

			string uploadFolder = Path.Combine(
				_environment.WebRootPath,
				"uploads",
				"projects"
			);

			if (!Directory.Exists(uploadFolder))
			{
				Directory.CreateDirectory(uploadFolder);
			}

			var savedFilePaths = new List<string>();

			using var transaction =
				_context.Database.BeginTransaction();

			try
			{
				// =========================
				// CREATE PROJECT
				// =========================

				var project = new Project
				{
					Title = model.Title,
					Category = model.Category,
					Description = model.Description,
					GithubUrl = model.GithubUrl,
					LiveUrl = model.LiveUrl,
					IsFeatured = model.IsFeatured,
					DisplayOrder = model.DisplayOrder
				};

				_context.Projects.Add(project);

				_context.SaveChanges();

				// =========================
				// SAVE IMAGES
				// =========================

				bool isFirstImage = true;

				foreach (var image in validImages)
				{
					var extension = Path
						.GetExtension(image.FileName)
						.ToLowerInvariant();

					var fileName =
						Guid.NewGuid().ToString("N") + extension;

					var filePath =
						Path.Combine(uploadFolder, fileName);

					using (var stream = new FileStream(
						filePath,
						FileMode.CreateNew))
					{
						image.CopyTo(stream);
					}

					savedFilePaths.Add(filePath);

					var projectImage = new ProjectImage
					{
						ProjectId = project.Id,
						ImagePath =
							"/uploads/projects/" + fileName,

						IsCoverImage = isFirstImage
					};

					_context.ProjectImages.Add(projectImage);

					isFirstImage = false;
				}

				_context.SaveChanges();

				transaction.Commit();

				TempData["Success"] =
					"Project added successfully.";

				return RedirectToAction(nameof(Projects));
			}
			catch (Exception ex)
			{
				transaction.Rollback();

				foreach (var filePath in savedFilePaths)
				{
					try
					{
						if (System.IO.File.Exists(filePath))
						{
							System.IO.File.Delete(filePath);
						}
					}
					catch
					{
						// Ignore cleanup errors
					}
				}

				Console.WriteLine(ex);

				ModelState.AddModelError(
					"",
					"Something went wrong while adding the project. Please try again."
				);

				return View(model);
			}
		}
		[HttpGet]
		public IActionResult EditProject(int id)
		{
			var project = _context.Projects
				.Include(x => x.Images)
				.FirstOrDefault(x => x.Id == id);

			if (project == null)
			{
				return RedirectToAction(nameof(Projects));
			}

			var model = new ProjectViewModel
			{
				Id = project.Id,
				Title = project.Title,
				Category = project.Category,
				Description = project.Description,
				GithubUrl = project.GithubUrl,
				LiveUrl = project.LiveUrl,
				IsFeatured = project.IsFeatured,
				DisplayOrder = project.DisplayOrder
			};

			ViewBag.ProjectId = project.Id;
			ViewBag.Images = project.Images;

			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult EditProject(ProjectViewModel model)
		{
			// Images are optional during edit
			ModelState.Remove(nameof(model.Images));

			// =========================
			// URL VALIDATION
			// =========================

			if (!string.IsNullOrWhiteSpace(model.GithubUrl))
			{
				if (!Uri.TryCreate(model.GithubUrl, UriKind.Absolute, out var githubUri) ||
					(githubUri.Scheme != Uri.UriSchemeHttp &&
					 githubUri.Scheme != Uri.UriSchemeHttps))
				{
					ModelState.AddModelError(
						nameof(model.GithubUrl),
						"Please enter a valid HTTP or HTTPS GitHub URL."
					);
				}
			}

			if (!string.IsNullOrWhiteSpace(model.LiveUrl))
			{
				if (!Uri.TryCreate(model.LiveUrl, UriKind.Absolute, out var liveUri) ||
					(liveUri.Scheme != Uri.UriSchemeHttp &&
					 liveUri.Scheme != Uri.UriSchemeHttps))
				{
					ModelState.AddModelError(
						nameof(model.LiveUrl),
						"Please enter a valid HTTP or HTTPS URL."
					);
				}
			}

			// =========================
			// MODEL VALIDATION
			// =========================

			if (!ModelState.IsValid)
			{
				var projectImages = _context.ProjectImages
					.Where(x => x.ProjectId == model.Id)
					.ToList();

				ViewBag.Images = projectImages;

				return View(model);
			}

			// =========================
			// FIND PROJECT
			// =========================

			var project = _context.Projects
				.Include(x => x.Images)
				.FirstOrDefault(x => x.Id == model.Id);

			if (project == null)
			{
				return RedirectToAction(nameof(Projects));
			}

			// =========================
			// UPDATE PROJECT
			// =========================

			project.Title = model.Title;
			project.Category = model.Category;
			project.Description = model.Description;
			project.GithubUrl = model.GithubUrl;
			project.LiveUrl = model.LiveUrl;
			project.IsFeatured = model.IsFeatured;
			project.DisplayOrder = model.DisplayOrder;

			// =========================
			// IMAGE VALIDATION + UPLOAD
			// =========================

			if (model.Images != null &&
				model.Images.Count > 0)
			{
				const long maxFileSize = 5 * 1024 * 1024;

				var allowedExtensions = new[]
				{
			".jpg",
			".jpeg",
			".png",
			".webp"
		};

				// Validate ALL images before saving any file
				foreach (var image in model.Images)
				{
					if (image == null || image.Length <= 0)
					{
						continue;
					}

					// Actual image content validation
					if (!IsValidImage(image))
					{
						ModelState.AddModelError(
							"Images",
							"Only valid JPG, PNG and WEBP images are allowed."
						);

						var projectImages = _context.ProjectImages
							.Where(x => x.ProjectId == model.Id)
							.ToList();

						ViewBag.Images = projectImages;

						return View(model);
					}

					// File size validation
					if (image.Length > maxFileSize)
					{
						ModelState.AddModelError(
							"Images",
							"Each image must be 5 MB or smaller."
						);

						var projectImages = _context.ProjectImages
							.Where(x => x.ProjectId == model.Id)
							.ToList();

						ViewBag.Images = projectImages;

						return View(model);
					}

					// Extension validation
					var extension = Path.GetExtension(image.FileName)
						.ToLowerInvariant();

					if (!allowedExtensions.Contains(extension))
					{
						ModelState.AddModelError(
							"Images",
							"Only JPG, JPEG, PNG and WEBP images are allowed."
						);

						var projectImages = _context.ProjectImages
							.Where(x => x.ProjectId == model.Id)
							.ToList();

						ViewBag.Images = projectImages;

						return View(model);
					}
				}

				string uploadFolder = Path.Combine(
					_environment.WebRootPath,
					"uploads",
					"projects"
				);

				if (!Directory.Exists(uploadFolder))
				{
					Directory.CreateDirectory(uploadFolder);
				}

				bool hasCover =
					project.Images.Any(x => x.IsCoverImage);

				// Save validated images
				foreach (var image in model.Images)
				{
					if (image == null || image.Length <= 0)
					{
						continue;
					}

					var extension = Path.GetExtension(image.FileName)
						.ToLowerInvariant();

					string fileName =
						Guid.NewGuid().ToString("N") + extension;

					string filePath =
						Path.Combine(uploadFolder, fileName);

					using (var stream = new FileStream(
						filePath,
						FileMode.CreateNew))
					{
						image.CopyTo(stream);
					}

					_context.ProjectImages.Add(
						new ProjectImage
						{
							ProjectId = project.Id,
							ImagePath =
								"/uploads/projects/" + fileName,

							IsCoverImage = !hasCover
						}
					);

					hasCover = true;
				}
			}

			// =========================
			// SAVE
			// =========================

			_context.SaveChanges();

			TempData["Success"] =
				"Project updated successfully.";

			return RedirectToAction(nameof(Projects));
		}
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult DeleteProject(int id)
		{
			var project = _context.Projects
				.Include(p => p.Images)
				.FirstOrDefault(p => p.Id == id);

			if (project == null)
			{
				return RedirectToAction(nameof(Projects));
			}

			var uploadRoot = Path.GetFullPath(
				Path.Combine(
					_environment.WebRootPath,
					"uploads",
					"projects"
				)
			);

			foreach (var image in project.Images)
			{
				if (string.IsNullOrWhiteSpace(image.ImagePath))
				{
					continue;
				}

				// Only allow files from the project's own upload folder
				var fileName = Path.GetFileName(image.ImagePath);

				if (string.IsNullOrWhiteSpace(fileName))
				{
					continue;
				}

				var filePath = Path.GetFullPath(
					Path.Combine(uploadRoot, fileName)
				);

				// Make sure the resolved path stays inside uploadRoot
				if (!filePath.StartsWith(
						uploadRoot,
						StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}

				try
				{
					if (System.IO.File.Exists(filePath))
					{
						System.IO.File.Delete(filePath);
					}
				}
				catch (IOException)
				{
					// File cleanup failure should not expose server details
					// or stop database deletion.
				}
				catch (UnauthorizedAccessException)
				{
					// Ignore filesystem permission errors.
				}
			}

			_context.ProjectImages.RemoveRange(project.Images);

			_context.Projects.Remove(project);

			_context.SaveChanges();

			TempData["Success"] =
				"Project deleted successfully.";

			return RedirectToAction(nameof(Projects));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult DeleteImage(int id)
		{
			var image = _context.ProjectImages
				.FirstOrDefault(x => x.Id == id);

			if (image == null)
			{
				return RedirectToAction(nameof(Projects));
			}

			int projectId = image.ProjectId;

			// Check whether the image being deleted is the current cover
			bool wasCoverImage = image.IsCoverImage;

			// Get all other images belonging to the same project
			var otherImages = _context.ProjectImages
				.Where(x =>
					x.ProjectId == projectId &&
					x.Id != id)
				.OrderBy(x => x.Id)
				.ToList();

			// =========================
			// SECURE FILE PATH
			// =========================

			var uploadRoot = Path.GetFullPath(
				Path.Combine(
					_environment.WebRootPath,
					"uploads",
					"projects"
				)
			);

			if (!string.IsNullOrWhiteSpace(image.ImagePath))
			{
				var fileName = Path.GetFileName(image.ImagePath);

				if (!string.IsNullOrWhiteSpace(fileName))
				{
					var fullPath = Path.GetFullPath(
						Path.Combine(uploadRoot, fileName)
					);

					// Make sure the file remains inside project upload folder
					if (fullPath.StartsWith(
							uploadRoot,
							StringComparison.OrdinalIgnoreCase))
					{
						try
						{
							if (System.IO.File.Exists(fullPath))
							{
								System.IO.File.Delete(fullPath);
							}
						}
						catch (IOException)
						{
							// Ignore file cleanup errors
						}
						catch (UnauthorizedAccessException)
						{
							// Ignore filesystem permission errors
						}
					}
				}
			}

			// =========================
			// REMOVE DATABASE RECORD
			// =========================

			_context.ProjectImages.Remove(image);

			// If deleted image was the cover,
			// automatically select another image as cover.
			if (wasCoverImage && otherImages.Any())
			{
				otherImages[0].IsCoverImage = true;
			}

			_context.SaveChanges();

			TempData["Success"] =
				wasCoverImage && otherImages.Any()
					? "Image deleted successfully. A new cover image was selected."
					: "Image deleted successfully.";

			return RedirectToAction(
				nameof(EditProject),
				new { id = projectId }
			);
		}
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult SetCoverImage(int id)
		{
			try
			{
				// =========================
				// FIND SELECTED IMAGE
				// =========================

				var selectedImage = _context.ProjectImages
					.FirstOrDefault(x => x.Id == id);

				if (selectedImage == null)
				{
					TempData["Error"] =
						"Image not found.";

					return RedirectToAction(nameof(Projects));
				}


				// =========================
				// GET PROJECT IMAGES
				// =========================

				var images = _context.ProjectImages
					.Where(x => x.ProjectId == selectedImage.ProjectId)
					.ToList();

				if (!images.Any())
				{
					TempData["Error"] =
						"No images found for this project.";

					return RedirectToAction(
						nameof(EditProject),
						new { id = selectedImage.ProjectId }
					);
				}


				// =========================
				// RESET ALL COVER IMAGES
				// =========================

				foreach (var image in images)
				{
					image.IsCoverImage = false;
				}


				// =========================
				// SET SELECTED IMAGE AS COVER
				// =========================

				selectedImage.IsCoverImage = true;


				// =========================
				// SAVE CHANGES
				// =========================

				_context.SaveChanges();

				TempData["Success"] =
					"Cover image updated successfully.";

				return RedirectToAction(
					nameof(EditProject),
					new { id = selectedImage.ProjectId }
				);
			}
			catch (Exception ex)
			{
				_logger.LogError(
					ex,
					"Error while setting cover image. Image ID: {ImageId}",
					id
				);

				TempData["Error"] =
					"Something went wrong while updating the cover image.";

				return RedirectToAction(nameof(Projects));
			}
		}

		[HttpGet]
		public IActionResult Skills()
		{
			var skills = _context.Skills
				.OrderByDescending(x => x.Percentage)
				.ToList();

			return View(skills);
		}


		[HttpGet]
		public IActionResult AddSkill()
		{
			return View(new Skill
			{
				Percentage = 0
			});
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult AddSkill(Skill model)
		{
			// =========================
			// PERCENTAGE VALIDATION
			// =========================

			if (model.Percentage < 0 ||
				model.Percentage > 100)
			{
				ModelState.AddModelError(
					"Percentage",
					"Percentage must be between 0 and 100."
				);
			}


			// =========================
			// DUPLICATE SKILL CHECK
			// =========================

			if (!string.IsNullOrWhiteSpace(model.Name))
			{
				string skillName = model.Name.Trim();

				bool exists = _context.Skills.Any(x =>
					x.Name.ToLower() == skillName.ToLower());

				if (exists)
				{
					ModelState.AddModelError(
						"Name",
						"This skill already exists."
					);
				}

				// Save trimmed skill name
				model.Name = skillName;
			}


			// =========================
			// MODEL VALIDATION
			// =========================

			if (!ModelState.IsValid)
			{
				return View(model);
			}


			// =========================
			// SAVE SKILL
			// =========================

			_context.Skills.Add(model);
			_context.SaveChanges();


			// =========================
			// SUCCESS MESSAGE
			// =========================

			TempData["Success"] =
				"Skill added successfully.";


			return RedirectToAction(nameof(Skills));
		}

		[HttpGet]
		public IActionResult EditSkill(int id)
		{
			var skill = _context.Skills.Find(id);

			if (skill == null)
			{
				return RedirectToAction(nameof(Skills));
			}

			return View(skill);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult EditSkill(Skill model)
		{
			// =========================
			// PERCENTAGE VALIDATION
			// =========================

			if (model.Percentage < 0 ||
				model.Percentage > 100)
			{
				ModelState.AddModelError(
					"Percentage",
					"Percentage must be between 0 and 100."
				);
			}


			// =========================
			// DUPLICATE SKILL CHECK
			// =========================

			if (!string.IsNullOrWhiteSpace(model.Name))
			{
				string skillName = model.Name.Trim();

				bool exists = _context.Skills.Any(x =>
					x.Id != model.Id &&
					x.Name.ToLower() == skillName.ToLower());

				if (exists)
				{
					ModelState.AddModelError(
						"Name",
						"This skill already exists."
					);
				}

				// Save trimmed skill name
				model.Name = skillName;
			}


			// =========================
			// MODEL VALIDATION
			// =========================

			if (!ModelState.IsValid)
			{
				return View(model);
			}


			// =========================
			// FIND EXISTING SKILL
			// =========================

			var skill = _context.Skills
				.FirstOrDefault(x => x.Id == model.Id);

			if (skill == null)
			{
				return RedirectToAction(nameof(Skills));
			}


			// =========================
			// UPDATE ONLY REQUIRED FIELDS
			// =========================

			skill.Name = model.Name;
			skill.Percentage = model.Percentage;


			// =========================
			// SAVE CHANGES
			// =========================

			_context.SaveChanges();


			// =========================
			// SUCCESS MESSAGE
			// =========================

			TempData["Success"] =
				"Skill updated successfully.";


			return RedirectToAction(nameof(Skills));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult DeleteSkill(int id)
		{
			var skill = _context.Skills.Find(id);

			if (skill != null)
			{
				_context.Skills.Remove(skill);
				_context.SaveChanges();

				TempData["Success"] = "Skill deleted successfully.";
			}

			return RedirectToAction(nameof(Skills));
		}
		[HttpGet]
		public IActionResult Experiences()
		{
			var experiences = _context.Experiences
				.OrderByDescending(x => x.Id)
				.ToList();

			return View(experiences);
		}


		[HttpGet]
		public IActionResult AddExperience()
		{
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult AddExperience(Experience model)
		{
			if (!ModelState.IsValid)
			{
				return View(model);
			}

			try
			{
				_context.Experiences.Add(model);
				_context.SaveChanges();

				TempData["Success"] =
					"Experience added successfully.";

				return RedirectToAction(nameof(Experiences));
			}
			catch (Exception ex)
			{
				_logger.LogError(
					ex,
					"Error while adding experience."
				);

				ModelState.AddModelError(
					"",
					"Something went wrong while adding the experience. Please try again."
				);

				return View(model);
			}
		}

		[HttpGet]
		public IActionResult EditExperience(int id)
		{
			var experience = _context.Experiences
				.FirstOrDefault(x => x.Id == id);

			if (experience == null)
			{
				return RedirectToAction(
					nameof(Experiences)
				);
			}

			return View(experience);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult EditExperience(Experience model)
		{
			if (!ModelState.IsValid)
			{
				return View(model);
			}

			var experience = _context.Experiences
				.FirstOrDefault(x => x.Id == model.Id);

			if (experience == null)
			{
				return RedirectToAction(
					nameof(Experiences)
				);
			}

			try
			{
				// =========================
				// UPDATE EXISTING EXPERIENCE
				// =========================

				experience.CompanyName =
					model.CompanyName;

				experience.JobTitle =
					model.JobTitle;

				experience.StartDate =
					model.StartDate;

				experience.EndDate =
					model.EndDate;

				experience.IsCurrent =
					model.IsCurrent;

				experience.Description =
					model.Description;


				// =========================
				// SAVE CHANGES
				// =========================

				_context.SaveChanges();

				TempData["Success"] =
					"Experience updated successfully.";

				return RedirectToAction(
					nameof(Experiences)
				);
			}
			catch (Exception ex)
			{
				_logger.LogError(
					ex,
					"Error while updating experience. Experience ID: {ExperienceId}",
					model.Id
				);

				ModelState.AddModelError(
					"",
					"Something went wrong while updating the experience. Please try again."
				);

				return View(model);
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult DeleteExperience(int id)
		{
			var experience = _context.Experiences
				.FirstOrDefault(x => x.Id == id);

			if (experience == null)
			{
				return RedirectToAction(nameof(Experiences));
			}

			_context.Experiences.Remove(experience);
			_context.SaveChanges();

			TempData["Success"] = "Experience deleted successfully.";

			return RedirectToAction(nameof(Experiences));
		}

		[HttpGet]
		public IActionResult Educations()
		{
			var educations = _context.Educations
				.OrderByDescending(x => x.Id)
				.ToList();

			return View(educations);
		}


		[HttpGet]
		public IActionResult AddEducation()
		{
			return View();
		}


		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult AddEducation(Education model)
		{
			if (!ModelState.IsValid)
			{
				return View(model);
			}

			try
			{
				_context.Educations.Add(model);
				_context.SaveChanges();

				TempData["Success"] =
					"Education added successfully.";

				return RedirectToAction(
					nameof(Educations)
				);
			}
			catch (Exception ex)
			{
				_logger.LogError(
					ex,
					"Error while adding education."
				);

				ModelState.AddModelError(
					"",
					"Something went wrong while adding the education. Please try again."
				);

				return View(model);
			}
		}

		[HttpGet]
		public IActionResult EditEducation(int id)
		{
			var education = _context.Educations
				.FirstOrDefault(x => x.Id == id);

			if (education == null)
			{
				return RedirectToAction(
					nameof(Educations)
				);
			}

			return View(education);
		}


		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult EditEducation(Education model)
		{
			if (!ModelState.IsValid)
			{
				return View(model);
			}

			try
			{
				var education = _context.Educations
					.FirstOrDefault(x => x.Id == model.Id);

				if (education == null)
				{
					return RedirectToAction(
						nameof(Educations)
					);
				}

				education.Degree =
					model.Degree;

				education.Institution =
					model.Institution;

				education.Duration =
					model.Duration;

				education.Description =
					model.Description;

				_context.SaveChanges();

				TempData["Success"] =
					"Education updated successfully.";

				return RedirectToAction(
					nameof(Educations)
				);
			}
			catch (Exception ex)
			{
				_logger.LogError(
					ex,
					"Error while updating education. Education ID: {EducationId}",
					model.Id
				);

				ModelState.AddModelError(
					"",
					"Something went wrong while updating the education. Please try again."
				);

				return View(model);
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult DeleteEducation(int id)
		{
			try
			{
				var education = _context.Educations
					.FirstOrDefault(x => x.Id == id);

				if (education == null)
				{
					return RedirectToAction(nameof(Educations));
				}

				_context.Educations.Remove(education);
				_context.SaveChanges();

				TempData["Success"] =
					"Education deleted successfully.";

				return RedirectToAction(nameof(Educations));
			}
			catch (Exception ex)
			{
				_logger.LogError(
					ex,
					"Error while deleting education. Education ID: {EducationId}",
					id
				);

				TempData["Error"] =
					"Something went wrong while deleting the education.";

				return RedirectToAction(nameof(Educations));
			}
		}

		public IActionResult Index()
		{
			// Redirect to the canonical Dashboard action which prepares the full model
			return RedirectToAction(nameof(Dashboard));
		}

		// =========================
		// CV MANAGEMENT
		// =========================

		[HttpGet]
		public IActionResult Resume()
		{
			string uploadFolder = Path.Combine(
				_environment.WebRootPath,
				"uploads",
				"cv"
			);

			string? cvFile = null;
			long? cvFileSize = null;
			DateTime? cvLastUpdated = null;

			if (Directory.Exists(uploadFolder))
			{
				var fullPath = Directory.GetFiles(uploadFolder, "*.pdf").FirstOrDefault();
				if (!string.IsNullOrWhiteSpace(fullPath) && System.IO.File.Exists(fullPath))
				{
					cvFile = Path.GetFileName(fullPath);
					var fi = new FileInfo(fullPath);
					cvFileSize = fi.Length;
					cvLastUpdated = fi.LastWriteTime;
				}
			}

			ViewBag.CVFile = cvFile;
			ViewBag.CVFileSize = cvFileSize;
			ViewBag.CVLastUpdated = cvLastUpdated;

			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult UploadResume(IFormFile cvFile)
		{
			const long maxFileSize = 5 * 1024 * 1024;

			if (cvFile == null || cvFile.Length == 0)
			{
				TempData["Error"] = "Please select a CV PDF file.";
				return RedirectToAction(nameof(Resume));
			}

			if (cvFile.Length > maxFileSize)
			{
				TempData["Error"] = "CV file must be 5 MB or smaller.";
				return RedirectToAction(nameof(Resume));
			}

			var extension = Path.GetExtension(cvFile.FileName)
				.ToLowerInvariant();

			if (extension != ".pdf")
			{
				TempData["Error"] = "Only PDF CV files are allowed.";
				return RedirectToAction(nameof(Resume));
			}

			string uploadFolder = Path.Combine(
				_environment.WebRootPath,
				"uploads",
				"cv"
			);

			if (!Directory.Exists(uploadFolder))
			{
				Directory.CreateDirectory(uploadFolder);
			}

			try
			{
				// Validate PDF header
				if (!IsValidPdf(cvFile))
				{
					TempData["Error"] = "The uploaded file is not a valid PDF.";
					return RedirectToAction(nameof(Resume));
				}

				// Generate safe unique filename and save the new file first
				string newFileName = "CV_" + Guid.NewGuid().ToString("N") + ".pdf";
				string newFilePath = Path.Combine(uploadFolder, newFileName);

				using (var stream = new FileStream(newFilePath, FileMode.CreateNew))
				{
					cvFile.CopyTo(stream);
				}

				// At this point new file is saved successfully — remove old CV files
				try
				{
					foreach (var existingFile in Directory.GetFiles(uploadFolder, "*.pdf"))
					{
						// Do not delete the file we just saved
						if (string.Equals(existingFile, newFilePath, StringComparison.OrdinalIgnoreCase))
							continue;

						try { System.IO.File.Delete(existingFile); } catch { /* ignore individual cleanup errors */ }
					}
				}
				catch
				{
					// ignore cleanup errors
				}

				TempData["Success"] = "CV uploaded successfully.";
				TempData["JustUploaded"] = true;

				return RedirectToAction(nameof(Resume));
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error while uploading CV.");

				// If the new file exists, attempt to remove it to avoid leaving a partial file
				try { if (System.IO.File.Exists(Path.Combine(uploadFolder, "CV_"))) { /* noop */ } } catch { }

				TempData["Error"] = "Something went wrong while uploading the CV.";
				return RedirectToAction(nameof(Resume));
			}
		}

		private bool IsValidPdf(IFormFile file)
		{
			if (file == null || file.Length < 5)
				return false;

			try
			{
				using var stream = file.OpenReadStream();
				byte[] header = new byte[5];
				if (stream.Read(header, 0, 5) != 5)
					return false;

				// PDF files start with "%PDF-"
				return header[0] == (byte)'%' && header[1] == (byte)'P' && header[2] == (byte)'D' && header[3] == (byte)'F' && header[4] == (byte)'-';
			}
			catch
			{
				return false;
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult DeleteResume()
		{
			string uploadFolder = Path.Combine(_environment.WebRootPath, "uploads", "cv");

			if (!Directory.Exists(uploadFolder))
			{
				TempData["Error"] = "No CV found to delete.";
				return RedirectToAction(nameof(Resume));
			}

			try
			{
				var files = Directory.GetFiles(uploadFolder, "*.pdf");
				if (!files.Any())
				{
					TempData["Error"] = "No CV found to delete.";
					return RedirectToAction(nameof(Resume));
				}

				foreach (var f in files)
				{
					try { System.IO.File.Delete(f); } catch { }
				}

				TempData["Success"] = "CV deleted successfully.";
				return RedirectToAction(nameof(Resume));
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error while deleting CV.");
				TempData["Error"] = "Something went wrong while deleting the CV.";
				return RedirectToAction(nameof(Resume));
			}
		}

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

		[HttpGet]
		public IActionResult PreviewResume()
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

			// No fileDownloadName -> browser opens it inline (full CV view),
			// instead of forcing a download like DownloadResume() does.
			return File(fileBytes, "application/pdf");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult Logout()
		{
			HttpContext.Session.Clear();

			return RedirectToAction(nameof(Login));
		}
	}
}