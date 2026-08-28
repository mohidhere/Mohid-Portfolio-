using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MohidPortfolio.Filters
{
	public class AdminAuthorizeAttribute : ActionFilterAttribute
	{
		public override void OnActionExecuting(
			ActionExecutingContext context)
		{
			// Allow Admin Login without authentication
			if (context.RouteData.Values["action"]?.ToString() == "Login")
			{
				base.OnActionExecuting(context);
				return;
			}

			var session = context.HttpContext.Session;

			var adminUser = session.GetString("AdminUser");

			if (string.IsNullOrWhiteSpace(adminUser))
			{
				context.Result = new RedirectToActionResult(
					"Login",
					"Admin",
					null
				);

				return;
			}

			base.OnActionExecuting(context);
		}
	}
}