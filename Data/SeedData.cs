using MovieBooking.Models;
using MovieBooking.Services;

namespace MovieBooking.Data;

/// Sample data (fictional titles). Runs on startup; only adds what is missing.
public static class SeedData
{
    public static void Initialize(AppDbContext db)
    {
        if (!db.Movies.Any())
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            Movie M(string title, string desc, string genre, string lang, int mins, double rating,
                    string cast, string director, int releaseOffsetDays) => new()
            {
                Title = title, Description = desc, Genre = genre, Language = lang, DurationMinutes = mins,
                Rating = rating, Cast = cast, Director = director, ReleaseDate = today.AddDays(releaseOffsetDays)
            };

            db.Movies.AddRange(
                M("The Last Lighthouse", "A retired sea captain returns to a remote lighthouse and uncovers a secret that has been buried for forty years.",
                    "Drama, Thriller", "English", 128, 8.1, "Marcus Hale, Elena Rossi, Tom Wilder", "Clara Whitmore", -12),
                M("Monsoon Express", "Two strangers share a delayed overnight train across the country and slowly rewrite each other's plans.",
                    "Romance, Drama", "Hindi", 142, 7.6, "Aarav Kapoor, Meera Nair, Rohit Sethi", "Anita Deshmukh", -20),
                M("Iron Harbour", "A dock inspector discovers a smuggling ring operating inside the city's largest port and has one night to expose it.",
                    "Action", "English", 119, 7.2, "Jake Moran, Priya Anand, Luis Ortega", "Daniel Kerr", -8),
                M("Kalyani's Kitchen", "When a small family restaurant is threatened with closure, three generations cook their way through one very long weekend.",
                    "Comedy, Family", "Telugu", 134, 7.9, "Ravi Teja Varma, Sunitha Rao, Naveen Babu", "S. Krishna Murthy", -15),
                M("Starfall Protocol", "An engineering crew on a failing orbital station must decide who goes home when only one escape pod works.",
                    "Sci-Fi", "English", 150, 8.4, "Nadia Okafor, Ben Archer, Yuki Tanaka", "Helena Vogt", -25),
                M("Night Bazaar", "A detective with a failing memory chases a jewel thief through a market that only opens after midnight.",
                    "Crime, Thriller", "Tamil", 126, 7.5, "Karthik Selvam, Divya Raman, Arjun Mohan", "Vikram Subbiah", -5),
                M("Paper Moons", "A girl who folds origami animals discovers that each one comes alive when the lights go out.",
                    "Animation, Family", "English", 96, 0, "Voices of Mia Chen, Oliver Grant, Sandra Bell", "Peter Lindqvist", 14),
                M("The Quiet Summit", "Five climbers attempt an unclimbed Himalayan peak and learn what they are willing to leave behind.",
                    "Adventure", "Hindi", 138, 0, "Karan Malhotra, Tara Bhatt, Imran Qureshi", "Rhea Banerjee", 30));

            db.Theatres.AddRange(
                new Theatre { Name = "Aurora Cinemas", Location = "City Centre Mall" },
                new Theatre { Name = "Silver Reel Multiplex", Location = "Station Road" },
                new Theatre { Name = "Orion Screens", Location = "Riverside Plaza" });
            db.SaveChanges();
        }

        // The database is persistent, so if every show is in the past, create a fresh week of demo shows.
        var startOfToday = DateTime.Today;
        if (!db.Shows.Any(s => s.StartTime >= startOfToday)) GenerateDemoShows(db);
    }

    private static void GenerateDemoShows(AppDbContext db)
    {
        var movies = db.Movies.ToList().Where(m => m.IsReleased).ToList();
        var theatres = db.Theatres.OrderBy(t => t.Id).ToList();
        var slots = new[] { (10, 30, 180m), (14, 0, 220m), (18, 30, 280m), (21, 45, 280m) };

        var shows = new List<Show>();
        foreach (var movie in movies)
            for (int d = 0; d < 7; d++)
                foreach (var th in theatres.Where(t => (t.Id + movie.Id) % 3 != 0)) // two of three theatres
                    foreach (var (h, mi, price) in slots)
                        shows.Add(new Show
                        {
                            MovieId = movie.Id, TheatreId = th.Id,
                            StartTime = DateTime.Today.AddDays(d).AddHours(h).AddMinutes(mi),
                            Price = th.Id == theatres[0].Id ? price + 40 : price
                        });
        db.Shows.AddRange(shows);
        db.SaveChanges();   // assigns show ids

        // Pretend some seats are already sold so the seat map looks realistic.
        var taken = new List<BookedSeat>();
        foreach (var show in shows)
        {
            var rnd = new Random(show.Id);
            var codes = new HashSet<string>();
            int target = rnd.Next(8, 36);
            while (codes.Count < target)
                codes.Add($"{(char)('A' + rnd.Next(DataStore.Rows))}{rnd.Next(1, DataStore.Cols + 1)}");
            taken.AddRange(codes.Select(c => new BookedSeat { ShowId = show.Id, Code = c }));
        }
        db.BookedSeats.AddRange(taken);
        db.SaveChanges();
    }
}
