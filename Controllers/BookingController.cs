using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FlixNow.Models;
using System.Security.Claims;

namespace FlixNow.Controllers
{
    [Authorize] // all operation on the booking function is required by the user login
    public class BookingController : Controller
    {
        private readonly AppDbContext _context;

        public BookingController(AppDbContext context)
        {
            _context = context;
        }

        // Booking seats（Book seats for a showtime）
        [HttpPost]
        public async Task<IActionResult> BookSeats(int showtimeId, string seatNumbers, decimal totalPrice)
        {
            var userEmail = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
            if (user == null)
                return Unauthorized();

            // check the showtime to get movieId
            var showtime = await _context.Showtimes.FindAsync(showtimeId);
            if (showtime == null)
                return NotFound("Showtime not found!");

            // 1. confirm and save the order
            var booking = new Booking
            {
                UserId = user.Id,
                ShowtimeId = showtimeId,
                MovieId = showtime.MovieId,
                SeatNumbers = seatNumbers,
                TotalPrice = totalPrice,
                BookingTime = DateTime.Now
            };
            _context.Bookings.Add(booking);

            // 2. take the seats：seatNumbers is "A2,B4,C1" following this format, which means the green available seat status will be the grey reserved seat status
            var seatLabelList = seatNumbers.Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var label in seatLabelList)
            {
                // define the label. For example "A2" -> row = 1, col = 2
                int row = label[0] - 'A' + 1;   // A -> 1, B -> 2, ...
                int col = int.Parse(label.Substring(1)); // 2

                // To check SeatStatus followed the rules
                var seat = await _context.SeatStatuses
                    .FirstOrDefaultAsync(s => s.ShowtimeId == showtimeId && s.Row == row && s.Column == col);

                if (seat != null)
                {
                    seat.IsBooked = true;
                }
            }
            await _context.SaveChangesAsync();

            return RedirectToAction("MyOrders");
        }

        private (int row, int col) ParseSeatLabel(string label)
        {
            // define your seats name format, like: "A1", "C3"
            int row = label[0] - 'A' + 1;
            int col = int.Parse(label.Substring(1));
            return (row, col);
        }

        // My orders page -- it will show the all the bookings of user
        public async Task<IActionResult> MyOrders()
        {
            var userEmail = User.FindFirst(ClaimTypes.Name)?.Value;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
            if (user == null)
            {
                return Unauthorized();
            }

            var bookings = await _context.Bookings
                .Where(b => b.UserId == user.Id)
                .Include(b => b.Movie)
                .Include(b => b.Showtime)
                 .ThenInclude(s => s.Hall)
                .ToListAsync();

            return View(bookings);
        }

        // order details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.Movie)
                .Include(b => b.Showtime)
                .Include(b => b.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (booking == null) return NotFound();

            // Only yourself or admin can check your bookings status(uncompleted part)
            var userEmail = User.FindFirst(ClaimTypes.Name)?.Value;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

            if (user == null || (booking.UserId != user.Id && user.Role != "Admin"))
                return Forbid();

            return View(booking);
        }

        // cancel function: give a chance for those user make wrong booking for the movie tickets
         // the users have 10 mins to cancel their orders.
         // if the time is over 10 mins, the order will be confirmed

        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            // 1. check the booking time if it is over 10 mins
            var now = DateTime.UtcNow;
            var bookingTime = booking.BookingTime;
            var elapsed = DateTime.UtcNow - bookingTime;
            if (elapsed.TotalMinutes > 10)
            {
                TempData["Error"] = "Sorry, you can only cancel your booking within 10 minutes of placing it.";
                return RedirectToAction("MyOrders");
            }

            // 2. transfer all the seats number to "row/column"
            var seatPairs = booking.SeatNumbers.Split(',')
                .Select(seat =>
                {
                    int row = seat[0] - 'A' + 1;
                    int col = int.Parse(seat.Substring(1));
                    return new { Row = row, Column = col };
                }).ToList();

            // 3. reset the these all seats status is- IsBooked is false
            foreach (var seat in seatPairs)
            {
                var seatStatus = _context.SeatStatuses.FirstOrDefault(s =>
                    s.ShowtimeId == booking.ShowtimeId &&
                    s.Row == seat.Row &&
                    s.Column == seat.Column);

                if (seatStatus != null)
                    seatStatus.IsBooked = false;
            }

            // 4. delete this order
            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Order canceled and seats released!";
            return RedirectToAction("MyOrders");
        }
    }
}
