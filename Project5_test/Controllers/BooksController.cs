using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project5_test.Models;
using System.Diagnostics;

namespace Project5_test.Controllers
{
    public class BooksController : Controller
    {
        private readonly MyDbContext _context;

        public BooksController(MyDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(string searchTerm)
        {
            if (HttpContext.Session.GetString("UserId") == null)
                return RedirectToAction("Login", "Account");

            var books = _context.Books.AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                books = books.Where(b =>
                    b.BookName.Contains(searchTerm) ||
                    b.BookId.ToString() == searchTerm);
            }

            return View(books.ToList());
        }

        //[HttpGet]
        //public IActionResult BorrowRequests(int bookId)
        //{
        //    return Content("Borrow Hit");
        //}

        [HttpPost]
        [ValidateAntiForgeryToken]

        public async Task<IActionResult> BorrowRequest(int bookId)
        {
            var userId = HttpContext.Session.GetInt32("UserId"); 

            if (userId == null)
                return RedirectToAction("Login", "Account"); 

            Borrowing borrow = new Borrowing
            {
                BookId = bookId,
                UserId = userId.Value,
                BorrowDate = DateTime.Now,
                StatusId = 1 
            };

            _context.Borrowings.Add(borrow);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your request has been sent to the admin successfully!";

            return RedirectToAction("BooksList"); 
        }



        [HttpPost]
        public async Task<IActionResult> ApproveBorrow(int borrowId)
        {
            var record = await _context.Borrowings
                .Include(r => r.Book)
                .Include(r => r.Status)
                .FirstOrDefaultAsync(r => r.BorrowId == borrowId);

            if (record == null) return NotFound();

            record.StatusId = 2; 
            record.BorrowDate = DateTime.Now;
            record.ReturnDate = null; 

            if (record.Book != null)
            {
                record.Book.StatusId = 2; 
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Borrow request approved successfully.";
            return RedirectToAction("BorrowRequests");
        }

        [HttpPost]
        public async Task<IActionResult> RejectBorrow(int borrowId)
        {
            var record = await _context.Borrowings
                .Include(r => r.Book)
                .FirstOrDefaultAsync(r => r.BorrowId == borrowId);

            if (record == null) return NotFound();

            record.StatusId = 3;

            if (record.Book != null)
            {
                record.Book.StatusId = 1;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Borrow request rejected.";
            return RedirectToAction("BorrowRequests");
        }
        [HttpPost]
        public async Task<IActionResult> ReturnBorrow(int bookId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var record = await _context.Borrowings
                .Include(r => r.Book)
                .FirstOrDefaultAsync(r => r.BookId == bookId && r.UserId == userId && r.StatusId == 2);

            if (record == null) return NotFound();

            record.StatusId = 4;
            record.ReturnDate = DateTime.Now;

            if (record.Book != null)
            {
                record.Book.StatusId = 1;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Book returned successfully.";
            return RedirectToAction("BooksList");
        }


        public IActionResult BooksList()
        {
            var books = _context.Books.ToList();
            return View(books); 
        }


        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
