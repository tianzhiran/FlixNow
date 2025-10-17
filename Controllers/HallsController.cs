    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Mvc.Rendering;
    using Microsoft.EntityFrameworkCore;
    using FlixNow.Models;
    using Microsoft.AspNetCore.Authorization;

    namespace FlixNow.Controllers
    {
        [Authorize(Roles = "Admin")]
        public class HallsController : Controller
        {
            private readonly AppDbContext _context;

            public HallsController(AppDbContext context)
            {
                _context = context;
            }

            // GET: Halls
            public async Task<IActionResult> Index()
            {
                return View(await _context.Halls.ToListAsync());
            }

            // GET: Halls/Details/5
            public async Task<IActionResult> Details(int? id)
            {
                if (id == null)
                {
                    return NotFound();
                }

                var hall = await _context.Halls
                    .FirstOrDefaultAsync(m => m.Id == id);
                if (hall == null)
                {
                    return NotFound();
                }

                return View(hall);
            }

            // GET: Halls/Create
            public IActionResult Create()
            {
                return View();
            }

            // POST: Halls/Create
            // To protect from overposting attacks, enable the specific properties you want to bind to.
            // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
            [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> Create([Bind("Id,Name,RowCount,ColumnCount")] Hall hall)
            {
                if (ModelState.IsValid)
                {
                    _context.Add(hall);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                return View(hall);
            }

            // GET: Halls/Edit/5
            public async Task<IActionResult> Edit(int? id)
            {
                if (id == null)
                {
                    return NotFound();
                }

                var hall = await _context.Halls.FindAsync(id);
                if (hall == null)
                {
                    return NotFound();
                }
                return View(hall);
            }

        // POST: Halls/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,RowCount,ColumnCount")] Hall hall)
        {
            if (id != hall.Id)
                return NotFound();

            // 检查关联
            bool hasShowtimes = await _context.Showtimes.AnyAsync(s => s.HallId == id);
            bool hasBookings = await _context.Bookings
                .Include(b => b.Showtime)
                .AnyAsync(b => b.Showtime.HallId == id);
            bool hasSeatStatus = await _context.SeatStatuses
                .Include(ss => ss.Showtime)
                .AnyAsync(ss => ss.Showtime.HallId == id);

            if (hasShowtimes || hasBookings || hasSeatStatus)
            {
                TempData["EditError"] = "This hall cannot be edited because it is associated with showtimes, bookings, or seat selections.";
                return RedirectToAction(nameof(Index));
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(hall);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!HallExists(hall.Id))
                        return NotFound();
                    else
                        throw;
                }
            }
            return View(hall);
        }
        // GET: Halls/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var hall = await _context.Halls
                .FirstOrDefaultAsync(m => m.Id == id);
            if (hall == null)
            {
                return NotFound();
            }

            // Check the Showtimes status, which means if the showtime is existed, the movie cannot be deleted
            bool hasShowtimes = await _context.Showtimes.AnyAsync(s => s.HallId == id);

            // Check Bookings status (judged by showtimes)
            bool hasBookings = await _context.Bookings
                .Include(b => b.Showtime)
                .AnyAsync(b => b.Showtime.HallId == id);

            // sumbmit to view to show
            ViewBag.HasShowtimes = hasShowtimes;
            ViewBag.HasBookings = hasBookings;

            return View(hall);
        }


        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            bool hasShowtimes = await _context.Showtimes.AnyAsync(s => s.HallId == id);
            bool hasBookings = await _context.Bookings
                .Include(b => b.Showtime)
                .AnyAsync(b => b.Showtime.HallId == id);

            if (hasShowtimes || hasBookings)
            {
                // reload the delete page and show the mistake info.
                var hall = await _context.Halls.FindAsync(id);
                ViewBag.HasShowtimes = hasShowtimes;
                ViewBag.HasBookings = hasBookings;
                ViewBag.DeleteError = "This hall cannot be deleted because it is associated with showtimes or bookings.";
                return View("Delete", hall);
            }

            var hallToDelete = await _context.Halls.FindAsync(id);
            if (hallToDelete != null)
            {
                _context.Halls.Remove(hallToDelete);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool HallExists(int id)
        {
            return _context.Halls.Any(e => e.Id == id);
        }
    }
}
