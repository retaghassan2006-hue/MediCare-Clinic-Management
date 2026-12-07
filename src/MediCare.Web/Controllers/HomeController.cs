using MediCare.Data.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class HomeController : Controller
{
    private readonly IUnitOfWork _uow;
    public HomeController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        ViewBag.Specializations = await _uow.Specializations.GetAllAsync();
        ViewBag.FeaturedDoctors = await _uow.Doctors.SearchAsync(null, null);
        ViewBag.TotalDoctors = await _uow.Doctors.CountAsync(d => d.IsApproved);
        ViewBag.TotalPatients = await _uow.Patients.CountAsync();
        return View();
    }

    public async Task<IActionResult> Services()
    {
        ViewBag.Specializations = await _uow.Specializations.GetAllAsync();
        ViewBag.FeaturedDoctors = await _uow.Doctors.SearchAsync(null, null);
        return View();
    }

    public IActionResult About() => View();

    [HttpGet]
    public IActionResult Contact() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Contact(string name, string email, string message)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(message))
        {
            ModelState.AddModelError(string.Empty, "Please fill in all fields.");
            return View();
        }
        TempData["Success"] = "Thank you! Your message was received — our team will contact you soon.";
        return RedirectToAction("Contact");
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
