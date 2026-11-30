using Microsoft.EntityFrameworkCore;
using MovieBooking.Data;
using MovieBooking.Models;

namespace MovieBooking.Services;

/// Service layer used by both the Razor pages and the JSON API. Data lives in SQLite via EF Core.
public class DataStore
{
    public const int Rows = 8;      // seat rows A..H
    public const int Cols = 12;     // seats per row
    public const int MaxSeats = 10; // per booking

    private readonly AppDbContext _db;

    public DataStore(AppDbContext db) => _db = db;

    public static bool IsValidSeat(string s) =>
        s != null && s.Length >= 2 && s[0] >= 'A' && s[0] < 'A' + Rows
        && int.TryParse(s.Substring(1), out var n) && n >= 1 && n <= Cols
        && s == s[0] + n.ToString();

    // ---------- Movies ----------
    public List<Movie> SearchMovies(string q, string lang)
    {
        var r = _db.Movies.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(lang))
        {
            var l = lang.Trim().ToLower();
            r = r.Where(m => m.Language.ToLower() == l);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            r = r.Where(m => EF.Functions.Like(m.Title, pat) || EF.Functions.Like(m.Genre, pat)
                          || EF.Functions.Like(m.Language, pat) || EF.Functions.Like(m.Cast, pat)
                          || EF.Functions.Like(m.Director, pat));
        }
        return r.OrderByDescending(m => m.Rating).ThenBy(m => m.Title).ToList();
    }

    public List<string> Languages() =>
        _db.Movies.Select(m => m.Language).Distinct().OrderBy(x => x).ToList();

    public Movie GetMovie(int id) => _db.Movies.AsNoTracking().FirstOrDefault(m => m.Id == id);

    public void SaveMovie(Movie m)
    {
        m.Rating = Math.Clamp(m.Rating, 0, 10);
        if (m.DurationMinutes < 1) m.DurationMinutes = 1;
        var e = m.Id == 0 ? null : _db.Movies.Find(m.Id);
        if (e == null)
        {
            m.Id = 0;
            _db.Movies.Add(m);
        }
        else
        {
            e.Title = m.Title; e.Description = m.Description; e.Genre = m.Genre; e.Language = m.Language;
            e.DurationMinutes = m.DurationMinutes; e.Rating = m.Rating; e.Cast = m.Cast;
            e.Director = m.Director; e.PosterUrl = m.PosterUrl; e.ReleaseDate = m.ReleaseDate;
        }
        _db.SaveChanges();
    }

    public void DeleteMovie(int id)
    {
        RemoveShows(_db.Shows.Where(s => s.MovieId == id));
        _db.Movies.Where(m => m.Id == id).ExecuteDelete();
    }

    // ---------- Theatres ----------
    public List<Theatre> Theatres() => _db.Theatres.AsNoTracking().OrderBy(t => t.Name).ToList();

    public Theatre GetTheatre(int id) => _db.Theatres.AsNoTracking().FirstOrDefault(t => t.Id == id);

    public void AddTheatre(string name, string location)
    {
        _db.Theatres.Add(new Theatre { Name = name.Trim(), Location = location?.Trim() });
        _db.SaveChanges();
    }

    public void DeleteTheatre(int id)
    {
        RemoveShows(_db.Shows.Where(s => s.TheatreId == id));
        _db.Theatres.Where(t => t.Id == id).ExecuteDelete();
    }

    // ---------- Shows ----------
    public Show GetShow(int id) => _db.Shows.AsNoTracking().FirstOrDefault(s => s.Id == id);

    public List<Show> AllShows() => _db.Shows.AsNoTracking().OrderBy(s => s.StartTime).ToList();

    public List<Show> ShowsForMovie(int movieId) =>
        _db.Shows.AsNoTracking().Where(s => s.MovieId == movieId).OrderBy(s => s.StartTime).ToList();

    public bool AddShow(int movieId, int theatreId, DateTime start, decimal price)
    {
        if (price <= 0 || !_db.Movies.Any(m => m.Id == movieId) || !_db.Theatres.Any(t => t.Id == theatreId))
            return false;
        _db.Shows.Add(new Show { MovieId = movieId, TheatreId = theatreId, StartTime = start, Price = price });
        _db.SaveChanges();
        return true;
    }

    public void DeleteShow(int id) => RemoveShows(_db.Shows.Where(s => s.Id == id));

    // Removes shows plus their demo seats. Real bookings are kept as history.
    private void RemoveShows(IQueryable<Show> shows)
    {
        var ids = shows.Select(s => s.Id);
        _db.BookedSeats.Where(b => b.BookingId == null && ids.Contains(b.ShowId)).ExecuteDelete();
        shows.ExecuteDelete();
    }

    // ---------- Bookings ----------
    public HashSet<string> BookedSeats(int showId) =>
        _db.BookedSeats.AsNoTracking().Where(s => s.ShowId == showId).Select(s => s.Code).ToList().ToHashSet();

    public Booking TryBook(int showId, string name, string email, List<string> seats, out string error)
    {
        error = null;
        var show = _db.Shows.AsNoTracking().FirstOrDefault(s => s.Id == showId);
        var movie = show == null ? null : _db.Movies.AsNoTracking().FirstOrDefault(m => m.Id == show.MovieId);
        var theatre = show == null ? null : _db.Theatres.AsNoTracking().FirstOrDefault(t => t.Id == show.TheatreId);
        if (movie == null || theatre == null) { error = "This show is no longer available."; return null; }
        if (seats.Count == 0 || seats.Count > MaxSeats || seats.Any(s => !IsValidSeat(s)))
        { error = $"Choose between 1 and {MaxSeats} seats."; return null; }

        const string taken = "Some of those seats were just booked by someone else. Please pick different seats.";
        if (BookedSeats(showId).Overlaps(seats)) { error = taken; return null; }

        var booking = new Booking
        {
            Id = "CT" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(),
            ShowId = showId, MovieId = movie.Id, MovieTitle = movie.Title, TheatreName = theatre.Name,
            ShowTime = show.StartTime, CustomerName = name, Email = email,
            Amount = seats.Count * show.Price, BookedAt = DateTime.Now,
            SeatRows = seats.Select(c => new BookedSeat { ShowId = showId, Code = c }).ToList()
        };

        try
        {
            _db.Bookings.Add(booking);
            _db.SaveChanges();   // the unique (ShowId, Code) index rejects a seat taken a split second earlier
            return booking;
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();
            error = taken;
            return null;
        }
    }

    public Booking GetBooking(string id)
    {
        var key = id?.Trim().ToUpperInvariant();
        return _db.Bookings.AsNoTracking().Include(b => b.SeatRows).FirstOrDefault(b => b.Id == key);
    }

    public List<Booking> BookingsByEmail(string email)
    {
        var e = email.Trim().ToLower();
        return _db.Bookings.AsNoTracking().Include(b => b.SeatRows)
            .Where(b => b.Email.ToLower() == e).ToList()
            .OrderByDescending(b => b.BookedAt).ToList();
    }

    public List<Booking> AllBookings() =>
        _db.Bookings.AsNoTracking().Include(b => b.SeatRows).ToList().OrderByDescending(b => b.BookedAt).ToList();
}
