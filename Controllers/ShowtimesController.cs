using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using FlixNow.Models;

namespace FlixNow.Controllers
{
    public class ShowtimesController : Controller
    {
        private readonly AppDbContext _context;

        public ShowtimesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Showtimes
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.Showtimes.Include(s => s.Movie).Include(s => s.Hall);
            return View(await appDbContext.ToListAsync());
        }

        // GET: Showtimes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var showtime = await _context.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Hall)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (showtime == null)
            {
                return NotFound();
            }

            // 如果想展示座位分布，可以查所有 seatStatus
            var seats = await _context.SeatStatuses
                .Where(s => s.ShowtimeId == id)
                .OrderBy(s => s.Row).ThenBy(s => s.Column)
                .ToListAsync();

            ViewBag.Seats = seats; // 传给 View

            return View(showtime);
        }
        //GET: Showtimes/Create
        // GET: Showtimes/Create
        public IActionResult Create()
        {
            ViewData["MovieId"] = new SelectList(_context.Movies, "Id", "Title");
            ViewData["HallId"] = new SelectList(_context.Halls, "Id", "Name"); // 新增
            return View();
        }

        // POST: Showtimes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,StartTime,MovieId,HallId,TicketPrice")] Showtime showtime)
        {
            if (!ModelState.IsValid)
            {
                // 先保存 showtime，生成 Id
                _context.Add(showtime);
                await _context.SaveChangesAsync();

                // 获取 hall 的布局信息
                var hall = await _context.Halls.FindAsync(showtime.HallId);
                if (hall != null)
                {
                    List<SeatStatus> seatStatuses = new List<SeatStatus>();

                    // 循环生成所有座位
                    for (int row = 1; row <= hall.RowCount; row++)
                    {
                        for (int col = 1; col <= hall.ColumnCount; col++)
                        {
                            seatStatuses.Add(new SeatStatus
                            {
                                ShowtimeId = showtime.Id,
                                Row = row,
                                Column = col,
                                IsBooked = false // 刚生成时全是未订
                            });
                        }
                    }

                    _context.SeatStatuses.AddRange(seatStatuses);
                    await _context.SaveChangesAsync();
                }

                return RedirectToAction(nameof(Index));
            }

            ViewData["MovieId"] = new SelectList(_context.Movies, "Id", "Title", showtime.MovieId);
            ViewData["HallId"] = new SelectList(_context.Halls, "Id", "Name", showtime.HallId);
            return View(showtime);
        }

        // GET: Showtimes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var showtime = await _context.Showtimes.FindAsync(id);
            if (showtime == null)
            {
                return NotFound();
            }
            ViewData["MovieId"] = new SelectList(_context.Movies, "Id", "Title", showtime.MovieId);
            ViewData["HallId"] = new SelectList(_context.Halls, "Id", "Name", showtime.HallId);
            return View(showtime);
        }

        // POST: Showtimes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,StartTime,MovieId,HallId,TicketPrice")] Showtime showtime)
        {
            if (id != showtime.Id)
            {
                return NotFound();
            }

            // 检查是否有相关 Booking
            bool hasBookings = await _context.Bookings.AnyAsync(b => b.ShowtimeId == id);
            if (hasBookings)
            {
                TempData["EditError"] = "Cannot edit this showtime because there are existing bookings.";
                // 返回 Edit 页（用户更直观知道不能编辑什么）
                return RedirectToAction(nameof(Edit), new { id = showtime.Id });
                // 或者 return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                try
                {
                    _context.Update(showtime);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ShowtimeExists(showtime.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["MovieId"] = new SelectList(_context.Movies, "Id", "Title", showtime.MovieId);
            ViewData["HallId"] = new SelectList(_context.Halls, "Id", "Name", showtime.HallId);
            return View(showtime);
        }
        // GET: Showtimes/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var showtime = await _context.Showtimes
                .Include(s => s.Movie)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (showtime == null)
            {
                return NotFound();
            }

            return View(showtime);
        }

        // POST: Showtimes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            // 查找所有关联的订单
            var bookings = _context.Bookings.Where(b => b.ShowtimeId == id);
            _context.Bookings.RemoveRange(bookings); // 删除所有相关订单

            // 删除该 showtime 下所有座位状态
            var seats = _context.SeatStatuses.Where(s => s.ShowtimeId == id);
            _context.SeatStatuses.RemoveRange(seats);

            // 删除 showtime 本身
            var showtimeToDelete = await _context.Showtimes.FindAsync(id);
            int? movieId = showtimeToDelete?.MovieId;

            if (showtimeToDelete != null)
            {
                _context.Showtimes.Remove(showtimeToDelete);
            }

            await _context.SaveChangesAsync();

            // 删除成功后，跳转回电影详情或列表
            if (movieId.HasValue)
                return RedirectToAction("Details", "Movies", new { id = movieId });
            return RedirectToAction(nameof(Index));
        }

        private bool ShowtimeExists(int id)
        {
            return _context.Showtimes.Any(e => e.Id == id);
        }
    }
}
