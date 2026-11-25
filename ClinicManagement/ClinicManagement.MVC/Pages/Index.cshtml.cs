
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.MVC.Pages
{
    public class IndexModel : PageModel
    {
        public IActionResult OnGet()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                    return RedirectToPage("/Admin/Index");

                if (User.IsInRole("Doctor"))
                    return RedirectToPage("/Doctor/Index");

                if (User.IsInRole("Receptionist"))
                    return RedirectToPage("/Receptionist/Index");
            }

            return RedirectToPage("/Account/Login");
        }
    }
}
