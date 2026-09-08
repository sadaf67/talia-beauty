using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TaliaBeauty.Models.ViewModels;

namespace TaliaBeauty.Controllers.Admin
{
    [Route("Admin/Account/[action]")]
    public class AccountController : Controller
    {
        private readonly SignInManager<IdentityUser> _signIn;

        public AccountController(SignInManager<IdentityUser> signIn)
        {
            _signIn = signIn;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
            => View("~/Views/Admin/Account/Login.cshtml", new LoginViewModel { ReturnUrl = returnUrl });

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("admin-login")]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View("~/Views/Admin/Account/Login.cshtml", model);

            var result = await _signIn.PasswordSignInAsync(model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    return LocalRedirect(model.ReturnUrl);
                return RedirectToAction("Index", "Dashboard");
            }

            ModelState.AddModelError("", result.IsLockedOut
                ? "به‌دلیل تلاش‌های ناموفق، ورود موقتاً قفل شد"
                : "ایمیل یا رمز عبور اشتباه است");
            return View("~/Views/Admin/Account/Login.cshtml", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signIn.SignOutAsync();
            return RedirectToAction("Login");
        }
    }
}
