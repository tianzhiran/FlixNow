using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FlixNow.Models;

namespace FlixNow.Controllers
{
    public class SeatController : Controller
    {
        private readonly AppDbContext _context;

        public SeatController(AppDbContext context)
        {
            _context = context;
        }

        // 1. GET: /Seat/Select?showtimeId=5
        public async Task<IActionResult> Select(int showtimeId)
        {
            var seats = await _context.SeatStatuses
                .Where(s => s.ShowtimeId == showtimeId)
                .OrderBy(s => s.Row).ThenBy(s => s.Column)
                .ToListAsync();

            var showtime = await _context.Showtimes
                .Include(s => s.Hall)
                .Include(s => s.Movie)
                .FirstOrDefaultAsync(s => s.Id == showtimeId);

            ViewBag.Hall = showtime?.Hall;
            ViewBag.ShowtimeId = showtimeId;
            ViewBag.TicketPrice = showtime?.TicketPrice ?? 0;
            ViewBag.HallName = showtime?.Hall?.Name ?? "-";
            ViewBag.StartTime = showtime?.StartTime ?? DateTime.Now;
            ViewBag.Duration = showtime?.Movie?.Duration ?? 120;
            ViewBag.EndTime = (showtime != null && showtime.Movie != null)
                ? showtime.StartTime.AddMinutes(showtime.Movie.Duration)
                : DateTime.Now.AddMinutes(120);
            ViewBag.MovieTitle = showtime?.Movie?.Title ?? "-";
            ViewBag.MoviePosterUrl = showtime?.Movie?.PosterUrl ?? "/images/default-movie-poster.png";
            return View(seats);
        }


        // 2. POST: /Seat/BookSeats
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookSeats(int showtimeId, List<int> seatIds)
        {
            var seats = await _context.SeatStatuses
                .Where(s => seatIds.Contains(s.Id) && s.ShowtimeId == showtimeId)
                .ToListAsync();

            foreach (var seat in seats)
            {
                seat.IsBooked = true;
            }
            await _context.SaveChangesAsync();

            // 选座成功跳转到成功页面
            return RedirectToAction("Success");
        }

        // 3. 选座成功提示页面（可选）
        public IActionResult Success()
        {
            return View();
        }
    }
}
