namespace MovieBooking.Models;

public class Movie
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string Genre { get; set; }
    public string Language { get; set; }
    public int DurationMinutes { get; set; }
    public double Rating { get; set; }
    public string Cast { get; set; }
    public string Director { get; set; }
    public string PosterUrl { get; set; }
    public DateOnly ReleaseDate { get; set; }

    public bool IsReleased => ReleaseDate <= DateOnly.FromDateTime(DateTime.Today);
    public string DurationText => $"{DurationMinutes / 60}h {DurationMinutes % 60}m";
    public string RatingText => Rating > 0 ? $"★ {Rating:0.0}" : "Not rated yet";
}

public class Theatre
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Location { get; set; }
}

public class Show
{
    public int Id { get; set; }
    public int MovieId { get; set; }
    public int TheatreId { get; set; }
    public DateTime StartTime { get; set; }
    public decimal Price { get; set; }
}

public class Booking
{
    public string Id { get; set; }
    public int ShowId { get; set; }
    public int MovieId { get; set; }
    public string MovieTitle { get; set; }      // snapshot, so history survives admin deletes
    public string TheatreName { get; set; }
    public DateTime ShowTime { get; set; }
    public string CustomerName { get; set; }
    public string Email { get; set; }
    public decimal Amount { get; set; }
    public DateTime BookedAt { get; set; }

    public List<BookedSeat> SeatRows { get; set; } = new();

    // Read-only helper used by the pages (not a database column).
    public List<string> Seats => SeatRows.Select(s => s.Code)
        .OrderBy(c => c[0]).ThenBy(c => int.Parse(c.Substring(1))).ToList();
}

/// One row per seat. A unique index on (ShowId, Code) makes double booking impossible.
/// BookingId is null for the demo "already taken" seats created by the seeder.
public class BookedSeat
{
    public int Id { get; set; }
    public string BookingId { get; set; }
    public int ShowId { get; set; }
    public string Code { get; set; }
}

public class TheatreShows
{
    public Theatre Theatre { get; set; }
    public List<Show> Shows { get; set; } = new();
}
