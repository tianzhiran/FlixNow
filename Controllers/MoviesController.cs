using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using FlixNow.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace FlixNow.Controllers
{

    [Authorize(Roles = "Customer,Admin")]
    public class MoviesController : Controller  
    {
        private readonly AppDbContext _context;


        public MoviesController(AppDbContext context)
        {
            _context = context;
           
        }

        // GET: Movies
        public async Task<IActionResult> Index()
        {
            return View(await _context.Movies.ToListAsync());
        }

        // GET: Movies/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movie = await _context.Movies
                .Include(m => m.Showtimes)
                .ThenInclude(s => s.Hall) // 这句非常关键！
                .FirstOrDefaultAsync(m => m.Id == id);
            if (movie == null)
            {
                return NotFound();
            }

            var showtimesByDate = movie.Showtimes
            .GroupBy(s => s.StartTime.Date)
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.OrderBy(s => s.StartTime).ToList());
            ViewBag.ShowtimesByDate = showtimesByDate;


            return View(movie);
        }

        // GET: Movies/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Movies/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Title,Description,PosterUrl,Genre,Rating,ReleaseDate,Duration")] Movie movie)
        {
            if (!ModelState.IsValid)
            {
                _context.Add(movie);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(movie);
        }

        // GET: Movies/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movie = await _context.Movies.FindAsync(id);
            if (movie == null)
            {
                return NotFound();
            }
            return View(movie);
        }

        // POST: Movies/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Description,PosterUrl,Genre,Rating,ReleaseDate,Duration")] Movie movie)
        {
            if (id != movie.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                try
                {
                    _context.Update(movie);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MovieExists(movie.Id))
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
            return View(movie);
        }

        // GET: Movies/Delete/5
        // GET: Movies/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movie = await _context.Movies
                .FirstOrDefaultAsync(m => m.Id == id);
            if (movie == null)
            {
                return NotFound();
            }

            // 检查是否有关联的 Showtimes
            var hasShowtimes = await _context.Showtimes.AnyAsync(s => s.MovieId == movie.Id);
            ViewBag.HasShowtimes = hasShowtimes; // 传递到 View
            return View(movie);
        }


        // POST: Movies/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _context.Movies.FindAsync(id);

            if (movie != null)
            {
                // 再次检查是否有关联的 Showtimes（防止绕过 GET 检查）
                var hasShowtimes = await _context.Showtimes.AnyAsync(s => s.MovieId == movie.Id);
                if (hasShowtimes)
                {
                    TempData["ErrorMessage"] = "This movie cannot be deleted because it is currently associated with one or more showtimes.";
                    return RedirectToAction(nameof(Index));
                }

                _context.Movies.Remove(movie);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool MovieExists(int id)
        {
            return _context.Movies.Any(e => e.Id == id);
        }

        // GET: Movies/TMDBDetails/550
        //public async Task<IActionResult> TMDBDetails(int? id)
        //{
        //    if (id == null)
        //        return NotFound();

        //    var englishData = await _movieApiService.GetMovieDetailsAsync(id.Value, "en-US");
        //    var chineseData = await _movieApiService.GetMovieDetailsAsync(id.Value, "zh-CN");

        //    if (englishData == null && chineseData == null)
        //    {
        //        ViewBag.Error = "No such movie found on TMDB (The Movie Database).";
        //        return View("TMDBDetailsNotFound");
        //    }

        //    var viewModel = new MovieDetailsViewModel
        //    {
        //        English = englishData,
        //        Chinese = chineseData
        //    };

        //    return View(viewModel);
        //}

    }
}
