using ERR.Models;
using ERR.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ERR.Controllers;

public class AccountController(UserManager<AppUser> users, SignInManager<AppUser> signIn, OtpService otp, EmailService mail, ILogger<AccountController> log) : Controller
{
    async Task<string?> SendCodeAsync(AppUser user, string purpose)
    {
        var code = await otp.IssueAsync(user.Id, purpose);
        if (code is null) return "Please wait a minute before asking for another code.";
        try { await mail.SendOtpAsync(user.Email!, user.FullName, code, purpose); return null; }
        catch (Exception e)
        {
            log.LogError(e, "Could not send OTP email");
            return "We could not send the email. Please try again.";
        }
    }

    IActionResult Home() => RedirectToAction("Index", "Home");

    [HttpGet]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true ? Home() : View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel m)
    {
        if (m.Role == AppRoles.Beneficiary && string.IsNullOrWhiteSpace(m.OrgName))
            ModelState.AddModelError(nameof(m.OrgName), "Enter your organisation name.");
        if (!ModelState.IsValid) return View(m);

        var existing = await users.FindByEmailAsync(m.Email);
        if (existing is { EmailConfirmed: true })
        {
            ModelState.AddModelError(nameof(m.Email), "This email is already registered.");
            return View(m);
        }
        if (existing is not null) await users.DeleteAsync(existing);

        var user = new AppUser
        {
            UserName = m.Email, Email = m.Email, FullName = m.FullName.Trim(), PhoneNumber = m.PhoneNumber,
            OrgName = m.Role == AppRoles.Beneficiary ? m.OrgName!.Trim() : null
        };
        var result = await users.CreateAsync(user, m.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            return View(m);
        }
        await users.AddToRoleAsync(user, m.Role);

        var err = await SendCodeAsync(user, OtpPurpose.Verify);
        if (err is not null) TempData["Error"] = err;
        return RedirectToAction(nameof(VerifyOtp), new { email = m.Email });
    }

    [HttpGet]
    public async Task<IActionResult> VerifyOtp(string? email)
    {
        var user = await users.FindByEmailAsync(email ?? "");
        if (user is null || user.EmailConfirmed) return RedirectToAction(nameof(Login));
        ViewBag.Wait = await otp.WaitSecondsAsync(user.Id, OtpPurpose.Verify);
        return View(new VerifyOtpViewModel { Email = user.Email! });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel m)
    {
        var user = await users.FindByEmailAsync(m.Email);
        if (user is null || user.EmailConfirmed) return RedirectToAction(nameof(Login));

        if (ModelState.IsValid)
        {
            if (await otp.VerifyAsync(user.Id, OtpPurpose.Verify, m.Code))
            {
                user.EmailConfirmed = true;
                await users.UpdateAsync(user);
                if (user.Status != Statuses.Active)
                {
                    TempData["Error"] = "Your account has been suspended. Please contact the admin.";
                    return RedirectToAction(nameof(Login));
                }
                await signIn.SignInAsync(user, false);
                return Home();
            }
            ModelState.AddModelError(nameof(m.Code), "That code is invalid or has expired.");
        }
        ViewBag.Wait = await otp.WaitSecondsAsync(user.Id, OtpPurpose.Verify);
        return View(m);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp(string? email)
    {
        var user = await users.FindByEmailAsync(email ?? "");
        if (user is null || user.EmailConfirmed) return RedirectToAction(nameof(Login));

        var err = await SendCodeAsync(user, OtpPurpose.Verify);
        if (err is null) TempData["Ok"] = "A new code is on its way."; else TempData["Error"] = err;
        return RedirectToAction(nameof(VerifyOtp), new { email = user.Email });
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return Home();
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel m, string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(m);

        var user = await users.FindByEmailAsync(m.Email);
        if (user is not null)
        {
            var check = await signIn.CheckPasswordSignInAsync(user, m.Password, true);
            if (check.Succeeded)
            {
                if (user.Status != Statuses.Active)
                {
                    ModelState.AddModelError("", "Your account has been suspended. Please contact the admin.");
                    return View(m);
                }
                if (!user.EmailConfirmed)
                {
                    var err = await SendCodeAsync(user, OtpPurpose.Verify);
                    if (err is not null) TempData["Error"] = err;
                    return RedirectToAction(nameof(VerifyOtp), new { email = user.Email });
                }
                await signIn.SignInAsync(user, false);
                return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : Home();
            }
            ModelState.AddModelError("", check.IsLockedOut ? "Too many attempts. Try again in 5 minutes." : "Incorrect email or password.");
        }
        else ModelState.AddModelError("", "Incorrect email or password.");
        return View(m);
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel m)
    {
        if (!ModelState.IsValid) return View(m);

        var user = await users.FindByEmailAsync(m.Email);
        if (user is { EmailConfirmed: true }) await SendCodeAsync(user, OtpPurpose.Reset);

        TempData["Ok"] = "If that email is registered, a code has been sent.";
        return RedirectToAction(nameof(ResetPassword), new { email = m.Email });
    }

    [HttpGet]
    public IActionResult ResetPassword(string? email) => View(new ResetPasswordViewModel { Email = email ?? "" });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel m)
    {
        if (!ModelState.IsValid) return View(m);

        var user = await users.FindByEmailAsync(m.Email);
        if (user is null || !await otp.VerifyAsync(user.Id, OtpPurpose.Reset, m.Code))
        {
            ModelState.AddModelError(nameof(m.Code), "That code is invalid or has expired.");
            return View(m);
        }

        var result = await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), m.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            return View(m);
        }
        await users.SetLockoutEndDateAsync(user, null);
        TempData["Ok"] = "Password updated. Log in with your new password.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }
}
