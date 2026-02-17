using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project5_test.Models;
using System.Diagnostics;

namespace Project5_test.Controllers
{
    public class RoomsController : Controller
    {
        private readonly MyDbContext _context;

        public RoomsController(MyDbContext context)
        {
            _context = context;
        }

        // 1. عرض جميع الغرف المتاحة للطلاب
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("UserId") == null)
                return RedirectToAction("Login", "Account");

            var rooms = _context.Rooms.Include(r => r.Status).ToList();
            return View(rooms);
        }

        // 2. فنكشن إرسال طلب الحجز (Request)
        [HttpPost]
        public IActionResult Reserve(int roomId, DateOnly reservationDate, TimeOnly startTime)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Login", "Account");

            int userId = int.Parse(userIdStr);

            // التحقق من القائمة السوداء (اختياري حسب رغبتك)
            bool isBlacklisted = _context.Blacklists.Any(b => b.UserId == userId);
            if (isBlacklisted)
            {
                TempData["Error"] = "You are blacklisted and cannot reserve rooms.";
                return RedirectToAction("Index");
            }

            // المتطلب: الحجز دائماً مدته ساعتين (Fixed duration of 2 hours)
            TimeOnly endTime = startTime.AddHours(2);

            // إنشاء سجل الحجز بحالة "Pending" (نفترض StatusId = 1)
            RoomReservation newReservation = new RoomReservation
            {
                RoomId = roomId,
                UserId = userId,
                ReservationDate = reservationDate,
                StartTime = startTime,
                EndTime = endTime,
                StatusId = 1 // 1 = Pending (بانتظار موافقة الأدمن)
            };

            _context.RoomReservations.Add(newReservation);
            _context.SaveChanges();

            TempData["Success"] = "Your reservation request for 2 hours has been sent to the admin.";
            return RedirectToAction("MyReservations");
        }

        // 3. عرض حجوزات الطالب الحالية والسابقة (View current and past activities)
        public IActionResult MyReservations()
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Login", "Account");

            int userId = int.Parse(userIdStr);

            var myRes = _context.RoomReservations
                .Include(r => r.Room)
                .Include(r => r.Status)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.ReservationDate)
                .ToList();

            return View(myRes);
        }

        [HttpPost]
        public IActionResult Cancel(int id)
        {
            var reservation = _context.RoomReservations.Find(id);

            if (reservation != null && reservation.StatusId == 1)
            {
                _context.RoomReservations.Remove(reservation);
                _context.SaveChanges();
                TempData["Success"] = "Reservation cancelled successfully.";
            }
            else
            {
                TempData["Error"] = "Cannot cancel an approved or rejected reservation.";
            }

            return RedirectToAction("MyReservations");
        }
    }
}