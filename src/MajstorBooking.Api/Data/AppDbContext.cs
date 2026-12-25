using MajstorBooking.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MajstorBooking.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Profession> Professions => Set<Profession>();
    public DbSet<CraftsmanProfile> Craftsmen => Set<CraftsmanProfile>();
    public DbSet<CraftsmanService> Services => Set<CraftsmanService>();
    public DbSet<WorkingHours> WorkingHours => Set<WorkingHours>();
    public DbSet<TimeOff> TimeOffs => Set<TimeOff>();
    public DbSet<WorkPhoto> WorkPhotos => Set<WorkPhoto>();
    public DbSet<BookingRequest> Requests => Set<BookingRequest>();
    public DbSet<WorkSegment> WorkSegments => Set<WorkSegment>();
    public DbSet<Place> Places => Set<Place>();
    public DbSet<TravelTime> TravelTimes => Set<TravelTime>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewReport> ReviewReports => Set<ReviewReport>();
    public DbSet<RequestPhoto> RequestPhotos => Set<RequestPhoto>();
    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.FullName).HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.BlockReason).HasMaxLength(500);
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne(x => x.Craftsman).WithOne(x => x.User).HasForeignKey<CraftsmanProfile>(x => x.UserId);
        });

        b.Entity<Profession>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.HasIndex(x => x.Name).IsUnique();
            e.HasData(
                new Profession { Id = 1, Name = "Vodoinstalater" },
                new Profession { Id = 2, Name = "Električar" },
                new Profession { Id = 3, Name = "Moler" },
                new Profession { Id = 4, Name = "Keramičar" },
                new Profession { Id = 5, Name = "Stolar" },
                new Profession { Id = 6, Name = "Bravar" },
                new Profession { Id = 7, Name = "Parketar" },
                new Profession { Id = 8, Name = "Zidar" },
                new Profession { Id = 9, Name = "Fasader" },
                new Profession { Id = 10, Name = "Krovopokrivač" },
                new Profession { Id = 11, Name = "Serviser klima uređaja" },
                new Profession { Id = 12, Name = "Serviser bele tehnike" });
        });

        b.Entity<CraftsmanProfile>(e =>
        {
            e.Property(x => x.City).HasMaxLength(100);
            e.Property(x => x.CitySearch).HasMaxLength(110);
            e.Property(x => x.Bio).HasMaxLength(2000);
            e.Property(x => x.ServiceArea).HasMaxLength(150);
            e.Property(x => x.Warranty).HasMaxLength(150);
            e.Property(x => x.AvatarFile).HasMaxLength(60);
            e.Property(x => x.BaseAddress).HasMaxLength(200);
            e.Property(x => x.BaseCity).HasMaxLength(100);
            e.Property(x => x.TravelBufferMinutes).HasDefaultValue(10).HasSentinel(-1);
            e.HasOne(x => x.BasePlace).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.CalendarVersion).IsConcurrencyToken();
            e.HasIndex(x => new { x.ProfessionId, x.CitySearch });
            e.HasOne(x => x.Profession).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.WorkingHours).WithOne().HasForeignKey(x => x.CraftsmanId);
            e.HasMany(x => x.TimeOffs).WithOne().HasForeignKey(x => x.CraftsmanId);
            e.HasMany(x => x.Photos).WithOne().HasForeignKey(x => x.CraftsmanId);
            e.HasMany(x => x.Cities).WithMany().UsingEntity("CraftsmanCities");
        });

        b.Entity<City>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Search).HasMaxLength(110);
            e.HasIndex(x => x.Search).IsUnique();
            e.HasData(SerbianCities.All);
        });

        b.Entity<Review>(e =>
        {
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.Property(x => x.Reply).HasMaxLength(1000);
            e.HasIndex(x => x.BookingRequestId).IsUnique();
            e.HasOne(x => x.BookingRequest).WithOne(x => x.Review).HasForeignKey<Review>(x => x.BookingRequestId);
            e.HasOne(x => x.Craftsman).WithMany(x => x.Reviews).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ReviewReport>(e =>
        {
            e.Property(x => x.Reason).HasMaxLength(500);
            e.HasIndex(x => new { x.ReviewId, x.UserId }).IsUnique();
            e.HasOne(x => x.User).WithMany().OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<RequestPhoto>().Property(x => x.File).HasMaxLength(60);

        b.Entity<WorkPhoto>(e =>
        {
            e.Property(x => x.File).HasMaxLength(60);
            e.Property(x => x.Caption).HasMaxLength(150);
        });

        b.Entity<CraftsmanService>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.PriceFrom).HasPrecision(12, 2);
            e.Property(x => x.PricePerUnit).HasPrecision(12, 2);
            e.Property(x => x.MinutesPerUnit).HasPrecision(8, 2);
            e.Property(x => x.Unit).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.QuantityHint).HasMaxLength(150);
        });

        b.Entity<TimeOff>().Property(x => x.Reason).HasMaxLength(200);

        b.Entity<BookingRequest>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Address).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.StatusReason).HasMaxLength(500);
            e.Property(x => x.Unit).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Quantity).HasPrecision(10, 2);
            e.Property(x => x.EstimatedPrice).HasPrecision(12, 2);
            e.Property(x => x.ProposedPrice).HasPrecision(12, 2);
            e.Property(x => x.CustomTitle).HasMaxLength(150);
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasIndex(x => new { x.CraftsmanId, x.Status, x.StartsAt });
            e.HasIndex(x => x.ClientId);
            e.HasOne(x => x.Client).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Craftsman).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Place).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Service).WithMany().OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Place>(e =>
        {
            e.Property(x => x.Query).HasMaxLength(320);
            e.Property(x => x.Label).HasMaxLength(200);
            e.HasIndex(x => x.Query).IsUnique();
        });
        b.Entity<TravelTime>().HasKey(x => new { x.FromPlaceId, x.ToPlaceId });

        b.Entity<WorkSegment>().HasIndex(x => new { x.BookingRequestId, x.EndsAt });

        b.Entity<Message>(e =>
        {
            e.Property(x => x.Text).HasMaxLength(2000);
            e.HasOne(x => x.Sender).WithMany().OnDelete(DeleteBehavior.Restrict);
        });

        // Baza ne pamti vremensku zonu, pa kolonama "...Utc" pri čitanju vraćamo oznaku UTC.
        var utc = new ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        foreach (var property in b.Model.GetEntityTypes().SelectMany(t => t.GetProperties()))
            if (property.Name.EndsWith("Utc"))
                property.SetValueConverter(utc);
    }
}
