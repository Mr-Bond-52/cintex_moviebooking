using Microsoft.EntityFrameworkCore;
using MovieBooking.Models;

namespace MovieBooking.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Theatre> Theatres => Set<Theatre>();
    public DbSet<Show> Shows => Set<Show>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookedSeat> BookedSeats => Set<BookedSeat>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<BookedSeat>().HasIndex(s => new { s.ShowId, s.Code }).IsUnique();
        b.Entity<Booking>().HasMany(x => x.SeatRows).WithOne().HasForeignKey(s => s.BookingId);
        b.Entity<Booking>().HasIndex(x => x.Email);
    }
}
