using MovieBooking.Models;
using MovieBooking.Services;

namespace MovieBooking.Api;

public record BookingRequest(int ShowId, string Name, string Email, List<string> Seats);

/// Small JSON API on top of the same DataStore the pages use.
public static class ApiEndpoints
{
    public static void MapApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/movies", (DataStore db, string q = null, string lang = null) => db.SearchMovies(q, lang));

        api.MapGet("/movies/{id:int}", (int id, DataStore db) =>
            db.GetMovie(id) is { } m ? Results.Ok(m) : Results.NotFound());

        api.MapGet("/movies/{id:int}/shows", (int id, DataStore db) =>
            db.ShowsForMovie(id).Where(s => s.StartTime > DateTime.Now).ToList());

        api.MapGet("/theatres", (DataStore db) => db.Theatres());

        api.MapGet("/shows/{id:int}/seats", (int id, DataStore db) =>
        {
            var show = db.GetShow(id);
            if (show == null) return Results.NotFound();
            return Results.Ok(new
            {
                showId = id, price = show.Price, rows = DataStore.Rows, cols = DataStore.Cols,
                booked = db.BookedSeats(id).OrderBy(s => s).ToList()
            });
        });

        api.MapPost("/bookings", (BookingRequest req, DataStore db) =>
        {
            if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Email) || !req.Email.Contains('@'))
                return Results.BadRequest(new { error = "Name and a valid email are required." });

            var seats = (req.Seats ?? new List<string>())
                .Select(s => s?.Trim().ToUpperInvariant()).Where(DataStore.IsValidSeat).Distinct().ToList();

            var booking = db.TryBook(req.ShowId, req.Name.Trim(), req.Email.Trim(), seats, out var error);
            return booking == null
                ? Results.BadRequest(new { error })
                : Results.Created($"/api/bookings/{booking.Id}", ToDto(booking));
        });

        api.MapGet("/bookings/{id}", (string id, DataStore db) =>
            db.GetBooking(id) is { } b ? Results.Ok(ToDto(b)) : Results.NotFound());

        api.MapGet("/bookings", (DataStore db, string email = null) =>
            string.IsNullOrWhiteSpace(email)
                ? Results.BadRequest(new { error = "Pass ?email=you@example.com" })
                : Results.Ok(db.BookingsByEmail(email).Select(ToDto)));
    }

    private static object ToDto(Booking b) => new
    {
        b.Id, b.ShowId, b.MovieTitle, b.TheatreName, b.ShowTime, b.CustomerName, b.Email,
        seats = b.Seats, b.Amount, b.BookedAt
    };
}
