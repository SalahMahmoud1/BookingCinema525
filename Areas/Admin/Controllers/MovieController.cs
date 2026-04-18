using BookingCinema525.DataAccess;
using BookingCinema525.Models;
using BookingCinema525.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static System.Net.Mime.MediaTypeNames;
using static System.Net.WebRequestMethods;

namespace BookingCinema525.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class MovieController : Controller
    {
        ApplicationDbContext _context = new ApplicationDbContext();
        public IActionResult Index(FilterMovieVm filter)
        {
            var movies = _context.Movies.AsQueryable();
            movies = movies.Include(m => m.Category);
            if (filter.MovieName is not null)
            {
                movies = movies.Where(m => m.Name.Contains(filter.MovieName));
                ViewBag.MovieName = filter.MovieName;
            }
            if (filter.MinPrice > 0)
            {
                movies = movies.Where(m => m.Price >= filter.MinPrice);
                ViewBag.MinPrice = filter.MinPrice;
            }
            if (filter.MaxPrice > 0)
            {
                movies = movies.Where(m => m.Price <= filter.MaxPrice);
                ViewBag.MaxPrice = filter.MaxPrice;
            }
            if (filter.CategoryId > 0)
            {
                movies = movies.Where(m => m.CategoryId == filter.CategoryId);
                ViewBag.CategoryId = filter.CategoryId;
            }
            if (filter.CinemaId > 0)
            {
                movies = movies.Where(p => p.CinemaId == filter.CinemaId);
                ViewBag.CinemaId = filter.CinemaId;
            }

            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Cinemas = _context.Cinemas.ToList();
            ViewBag.TotalPages = (int)Math.Ceiling(movies.Count() / 8.0);
            ViewBag.CurrentPage = filter.Page;
            movies = movies.Skip((filter.Page - 1) * 8).Take(8);
            return View(movies.ToList());
        }
        [HttpGet]
        public IActionResult Create()
        {
            var categories = _context.Categories.ToList();
            var cinemas = _context.Cinemas.ToList();
            var actor = _context.Actors.ToList();
            return View(new MovieVm()
            {
                Categories = categories,
                Cinemas = cinemas, 
                Actors = actor
                
            });
        }
        [HttpPost]
        public IActionResult Create(Movie movie, IFormFile ImgFile, List<IFormFile> SubImgFiles, List<int> ActorList)
        {
            if (ImgFile != null && ImgFile.Length > 0)
            {
                //var fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImgFile.FileName);
                var fileName = Guid.NewGuid().ToString() + "-" + ImgFile.FileName;
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\Images\\MovieImages", fileName);
                using (var stream = System.IO.File.Create(filePath))
                {
                    ImgFile.CopyTo(stream);
                }
                movie.MainImg = fileName;
            }
            var SavedMovie = _context.Movies.Add(movie);
            _context.SaveChanges();
            if (SubImgFiles != null && SubImgFiles.Count > 0)
            {
                foreach (var image in SubImgFiles)
                {
                    if (image != null && image.Length > 0)
                    {
                        //var fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImgFile.FileName);
                        var fileName = Guid.NewGuid().ToString() + "-" + image.FileName;
                        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\MovieImages\\MovieSubImages", fileName);
                        using (var stream = System.IO.File.Create(filePath))
                        {
                            image.CopyTo(stream);
                        }
                        _context.MovieSubImages.Add(new MovieSubImage()
                        {
                            MovieId = SavedMovie.Entity.Id,
                            Img = fileName,
                        });

                    }
                }
            }
            if (ActorList != null && ActorList.Count > 0)
            {
                foreach (var actor in ActorList)
                {
                    _context.ActorMovieLists.Add(new ActorMovieList()
                    {
                        MovieID = SavedMovie.Entity.Id,
                        ActorId = actor
                    });
                }
            }
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }
        public IActionResult Update(int id)
        {

            var movie = _context.Movies.FirstOrDefault(c => c.Id == id);
            if (movie == null)
            {
                return RedirectToAction("NotFoundPage", "Home");
            }
            return View(new MovieVm() 
            {
                Categories = _context.Categories.ToList(),
                Cinemas = _context.Cinemas.ToList(),
                MovieSubImage = _context.MovieSubImages.Where(p => p.MovieId == id).ToList(),
                ActorMovieLists = _context.ActorMovieLists.Where(p => p.MovieID == id).ToList(),
                Movie = movie
            });
        }
        [HttpPost]
        public IActionResult Update(Movie movie, IFormFile ImgFile, List<IFormFile> SubImgFiles, List<int> ActorList)
        {
            var movieInDb = _context.Movies.AsNoTracking().FirstOrDefault(m => m.Id == movie.Id);

            if (ImgFile != null && ImgFile.Length > 0)
            {
                //var fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImgFile.FileName);
                var fileName = Guid.NewGuid().ToString() + "-" + ImgFile.FileName;
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\MovieImages", fileName);
                using (var stream = System.IO.File.Create(filePath))
                {
                    ImgFile.CopyTo(stream);
                }
                movie.MainImg = fileName;
                var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\MovieImages", movieInDb.MainImg);

                if (System.IO.File.Exists(oldPath))
                {
                    System.IO.File.Delete(oldPath);
                }
            }
            else
            {
                movie.MainImg = movieInDb.MainImg;
            }
            _context.Movies.Update(movie);
            _context.SaveChanges();
            if (SubImgFiles != null && SubImgFiles.Count > 0)
            {
                // remove from DB
                var oldProductSubImages = _context.MovieSubImages.Where(p => p.MovieId == movie.Id);
                // remove Form wwwroot
                if (oldProductSubImages != null)
                {
                    _context.MovieSubImages.RemoveRange(oldProductSubImages);
                    foreach (var item in oldProductSubImages)
                    {
                        var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\MovieImages\\ProductSubImages", item.Img);
                        if (System.IO.File.Exists(oldImagePath))
                        {
                            System.IO.File.Delete(oldImagePath);
                        }
                    }
                }
                foreach (var image in SubImgFiles)
                {
                    if (image != null && image.Length > 0)
                    {
                        // insert in wwwroot
                        //var fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImgFile.FileName);
                        var fileName = Guid.NewGuid().ToString() + "-" + image.FileName;
                        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\MovieImages\\MovieSubImages", fileName);
                        using (var stream = System.IO.File.Create(filePath))
                        {
                            image.CopyTo(stream);
                        }
                        // insert in DB
                        _context.MovieSubImages.Add(new MovieSubImage()
                        {
                            MovieId = movie.Id,
                            Img = fileName,
                        });

                    }
                }
            }
            if (ActorList != null && ActorList.Count > 0)
            {
                // remove from DB
                var oldProductColors = _context.ActorMovieLists.Where(p => p.MovieID == movie.Id);
                if (oldProductColors is not null)
                {
                    _context.ActorMovieLists.RemoveRange(oldProductColors);
                }
                foreach (var actor in ActorList)
                {
                    _context.ActorMovieLists.Add(new ActorMovieList()
                    {
                        MovieID = movie.Id,
                        ActorId = actor,
                    });
                }
            }
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }
        public IActionResult Delete(int id)
        {
            var movie = _context.Movies.FirstOrDefault(c => c.Id == id);
            if (movie == null)
            {
                return RedirectToAction("NotFoundPage", "Home");
            }
            var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\MovieImages", movie.MainImg);

            if (System.IO.File.Exists(oldPath))
            {
                System.IO.File.Delete(oldPath);
            }
            var oldProductSubImages = _context.MovieSubImages.Where(p => p.MovieId == movie.Id);

            foreach (var item in oldProductSubImages)
            {
                var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\MovieImages\\ProductSubImages", item.Img);
                if (System.IO.File.Exists(oldImagePath))
                {
                    System.IO.File.Delete(oldImagePath);
                }
            }
            _context.Movies.Remove(movie);
            _context.SaveChanges();
            return RedirectToAction(nameof(Index));

        }

    }
}
