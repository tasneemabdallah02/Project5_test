using Microsoft.AspNetCore.Mvc;
using Project5_test.Models;
using Microsoft.EntityFrameworkCore;

public class AdminController : Controller
{
    private readonly MyDbContext _context;

    public AdminController(MyDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Login(string email, string password)
    {
        var admin = _context.Users
            .FirstOrDefault(u => u.Email == email && u.Password == password && u.Role == "Admin");

        if (admin != null)
        {
            HttpContext.Session.SetString("Role", "Admin");
            HttpContext.Session.SetInt32("UserId", admin.UserId);

            return RedirectToAction("Dashboard");
        }
        else
        {
            ViewBag.Error = "Invalid email or password!";
            return View();
        }
    }
    public IActionResult Dashboard()
    {
        if (HttpContext.Session.GetString("Role") != "Admin")
            return RedirectToAction("Login", "Account");

        ViewBag.UsersCount = _context.Users.Count();
        ViewBag.BooksCount = _context.Books.Count();
        ViewBag.PendingBorrows = _context.Borrowings.Count(b => b.StatusId == 1); 

        return View();
    }

    public IActionResult UsersList()
    {
        var users = _context.Users.ToList();
        return View(users);
    }

    public IActionResult UserDetails(int id)
    {
        var user = _context.Users
            .Include(u => u.Borrowings)
            .FirstOrDefault(u => u.UserId == id);
        return View(user);
    }

    [HttpPost]
    public IActionResult DeleteUser(int id)
    {
        var user = _context.Users.Find(id);
        if (user != null)
        {
            _context.Users.Remove(user);
            _context.SaveChanges();
        }
        return RedirectToAction("UsersList");
    }

    // GET: صفحة تأكيد الحذف
    [HttpGet]
    public IActionResult DeleteBook(int id)
    {
        var book = _context.Books.Find(id);
        if (book == null)
            return NotFound();
        return View(book); // سترسل الكتاب لصفحة تأكيد الحذف
    }

    // POST: تنفيذ الحذف بعد التأكيد
    [HttpPost]
    public IActionResult DeleteBookConfirmed(int id)
    {
        var book = _context.Books.Find(id);
        if (book != null)
        {
            _context.Books.Remove(book);
            _context.SaveChanges();
        }
        return RedirectToAction("BooksList");
    }


    public IActionResult BooksList()
    {
        var books = _context.Books.ToList();
        return View(books);
    }

    [HttpGet]
    public IActionResult EditBook(int id)
    {
        var book = _context.Books.Find(id);
        return View(book);
    }

    [HttpPost]
    public IActionResult EditBook(Book book)
    {
        if (ModelState.IsValid)
        {
            _context.Books.Update(book);
            _context.SaveChanges();
            return RedirectToAction("BooksList");
        }
        return View(book);
    }
    [HttpGet]
    public IActionResult AddBook() => View();

    [HttpPost]
    public IActionResult AddBook(Book book, IFormFile imageFile)
    {
        if (ModelState.IsValid)
        {
            if (imageFile != null)
            {
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images");
                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                string filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    imageFile.CopyTo(stream);
                }

                book.ImagePath = "/images/" + fileName;
            }

            _context.Books.Add(book);
            _context.SaveChanges();
            return RedirectToAction("BooksList", "Books");
        }

        return View(book);
    }

    public IActionResult ManageBorrows()
    {
        var borrows = _context.Borrowings
            .Include(b => b.Book)
            .Include(b => b.User)
            .Include(b => b.Status)
            .ToList();
        return View(borrows);
    }

    public IActionResult ManageReservations()
    {
        var reservations = _context.RoomReservations
            .Include(r => r.Room)
            .Include(r => r.User)
            .Include(r => r.Status)
            .ToList();
        return View(reservations); 
    }

    [HttpPost]
    public IActionResult ApproveReservation(int id)
    {
        var res = _context.RoomReservations.Find(id);
        if (res != null)
        {
            res.StatusId = 2; 
            _context.SaveChanges();
        }
        return RedirectToAction("ManageReservations");
    }

    [HttpPost]
    public IActionResult RejectReservation(int id)
    {
        var res = _context.RoomReservations.Find(id);
        if (res != null)
        {
            res.StatusId = 3; 
            _context.SaveChanges();
        }
        return RedirectToAction("ManageReservations");
    }
    [HttpPost]
    public IActionResult ConfirmBorrow(int id)
    {
        var borrow = _context.Borrowings.Find(id);
        if (borrow != null)
        {
            borrow.StatusId = 2; // Approved
            _context.SaveChanges();
        }
        return RedirectToAction("ManageBorrows");
    }

    [HttpPost]
    public IActionResult RejectBorrow(int id)
    {
        var borrow = _context.Borrowings.Find(id);
        if (borrow != null)
        {
            borrow.StatusId = 3; // Rejected
            _context.SaveChanges();
        }
        return RedirectToAction("ManageBorrows");
    }


}