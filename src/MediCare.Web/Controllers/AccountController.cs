using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IUnitOfWork _uow;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, IUnitOfWork uow)
    { _users = users; _signIn = signIn; _uow = uow; }

    [HttpGet] public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await _signIn.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);
        if (result.Succeeded)
        {
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return Redirect(model.ReturnUrl);
            var user = await _users.FindByEmailAsync(model.Email);
            if (user != null && await _users.IsInRoleAsync(user, "Admin")) return RedirectToAction("Dashboard", "Admin");
            if (user != null && await _users.IsInRoleAsync(user, "Doctor")) return RedirectToAction("Dashboard", "Doctor");
            if (user != null && await _users.IsInRoleAsync(user, "Patient")) return RedirectToAction("Dashboard", "Patient");
            return RedirectToAction("Index", "Home");
        }
        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return View(model);
    }

    [HttpGet] public IActionResult RegisterPatient() => View(new RegisterPatientViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterPatient(RegisterPatientViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = new ApplicationUser { UserName = model.Email, Email = model.Email, FullName = model.FullName, PhoneNumber = model.PhoneNumber, EmailConfirmed = true };
        var result = await _users.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }
        await _users.AddToRoleAsync(user, "Patient");
        await _uow.Patients.AddAsync(new Patient
        {
            ApplicationUserId = user.Id, DateOfBirth = model.DateOfBirth,
            BloodGroup = model.BloodGroup, Allergies = model.Allergies, EmergencyContact = model.EmergencyContact
        });
        await _uow.SaveChangesAsync();
        await _signIn.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Dashboard", "Patient");
    }

    [HttpGet]
    public async Task<IActionResult> RegisterDoctor()
    {
        ViewBag.Specializations = new SelectList(await _uow.Specializations.GetAllAsync(), "Id", "Name");
        return View(new RegisterDoctorViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterDoctor(RegisterDoctorViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Specializations = new SelectList(await _uow.Specializations.GetAllAsync(), "Id", "Name");
            return View(model);
        }
        var user = new ApplicationUser { UserName = model.Email, Email = model.Email, FullName = model.FullName, PhoneNumber = model.PhoneNumber, EmailConfirmed = true };
        var result = await _users.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            ViewBag.Specializations = new SelectList(await _uow.Specializations.GetAllAsync(), "Id", "Name");
            return View(model);
        }
        await _users.AddToRoleAsync(user, "Doctor");
        // New doctors are NOT approved until an admin approves them (Admin > Doctors).
        await _uow.Doctors.AddAsync(new Doctor
        {
            ApplicationUserId = user.Id, SpecializationId = model.SpecializationId,
            ConsultationFee = model.ConsultationFee, Bio = model.Bio, Location = model.Location, IsApproved = false
        });
        await _uow.SaveChangesAsync();
        await _signIn.SignInAsync(user, isPersistent: false);
        TempData["Info"] = "Your doctor account was created. An admin must approve it before patients can book with you.";
        return RedirectToAction("Dashboard", "Doctor");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();
}
