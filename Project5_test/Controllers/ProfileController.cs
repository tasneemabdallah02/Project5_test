using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.Scripting;
using Microsoft.EntityFrameworkCore;
using Project5_test.Models;
using BCrypt.Net;


namespace Project5_test.Controllers
{
    public class ProfileController : Controller
    {
        private readonly MyDbContext _context;

        public ProfileController(MyDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId==null)
            {
                return RedirectToAction("Login", "Account");
            }


            var user = _context.Users
                .Include(u => u.Borrowings).ThenInclude(b => b.Book)
                .Include(u => u.RoomReservations).ThenInclude(r => r.Room)
                .FirstOrDefault(u => u.UserId == userId.Value);

            if (user == null) return NotFound();

            return View(user);
        }
        public IActionResult Edit(int id)
        {
            var user = _context.Users.Find(id);
            return View(user);
        }

        [HttpPost]
        public IActionResult Edit(User model, string confirmPassword)
        {
            var user = _context.Users.Find(model.UserId);

            if (user == null)
                return RedirectToAction("Index");

            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.Phone = model.Phone;

            _context.SaveChanges();

            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ResetPassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var user = _context.Users.Find(userId);

            if (user == null)
                return RedirectToAction("Login", "Account");

            bool isOldPasswordCorrect = BCrypt.Net.BCrypt.Verify(oldPassword, user.Password);

            if (!isOldPasswordCorrect)
            {
                ViewBag.Error = "Old password is incorrect.";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "New passwords do not match.";
                return View();
            }

            user.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);
            _context.SaveChanges();

            ViewBag.Success = "Password updated successfully!";
            return View();
        }

    }
}