using DomainModel.Entities;
using Microsoft.EntityFrameworkCore;

namespace DAL;

public sealed class DmsDbContext : DbContext
{
    // Конструктор без параметров нужен инструментам EF при создании миграций.
    public DmsDbContext() { }
    public DmsDbContext(DbContextOptions<DmsDbContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (!options.IsConfigured)
            options.UseSqlServer(@"Server=ASUS\ISPU;Database=DMSDb;Integrated Security=True;TrustServerCertificate=True");
        options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    }

    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Model> Models => Set<Model>();
    public DbSet<Trim> Trims => Set<Trim>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AdditionalService> AdditionalServices => Set<AdditionalService>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<TradeIn> TradeIns => Set<TradeIn>();
    public DbSet<Credit> Credits => Set<Credit>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderService> OrderServices => Set<OrderService>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AdditionalService>().HasKey(x => x.ServiceId);
        b.Entity<Brand>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Model>().HasIndex(x => new { x.BrandId, x.ModelName, x.BodyType }).IsUnique();
        b.Entity<Trim>().HasIndex(x => new { x.ModelId, x.TrimName }).IsUnique();
        b.Entity<Trim>().Property(x => x.EngineVolume).HasPrecision(4, 1);
        b.Entity<Car>().Property(x => x.Vin).HasMaxLength(17);
        b.Entity<Car>().HasIndex(x => x.Vin).IsUnique();
        b.Entity<Car>().Property(x => x.IsSold).IsConcurrencyToken();
        b.Entity<Car>().ToTable(t => t.HasCheckConstraint("CK_Car", "[Price]>0 AND [Mileage]>=0 AND LEN([Vin])=17"));
        b.Entity<Client>().HasIndex(x => x.Passport).IsUnique();
        b.Entity<User>().HasIndex(x => x.Login).IsUnique();
        b.Entity<User>().HasIndex(x => x.EmployeeId).IsUnique();
        b.Entity<User>().HasIndex(x => x.ClientId).IsUnique();
        b.Entity<User>().ToTable(t => t.HasCheckConstraint("CK_User",
            "([Role]=0 AND ClientId IS NOT NULL AND EmployeeId IS NULL) OR " +
            "([Role] IN (1,2) AND ClientId IS NULL AND EmployeeId IS NOT NULL)"));
        b.Entity<Promotion>().ToTable(t => t.HasCheckConstraint("CK_Promotion",
            "[StartDate]<=[EndDate] AND [DiscountPercent] BETWEEN 0 AND 100"));
        b.Entity<Order>().HasIndex(x => x.CarId).IsUnique();
        b.Entity<Order>().HasIndex(x => x.TradeInId).IsUnique();
        b.Entity<Order>().ToTable(t => t.HasCheckConstraint("CK_Order", "[TotalPrice]>=0"));
        b.Entity<OrderService>().HasIndex(x => new { x.OrderId, x.ServiceId }).IsUnique();
        b.Entity<OrderService>().HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId);
        b.Entity<Credit>().HasOne(x => x.Order).WithOne(x => x.Credit).HasForeignKey<Credit>(x => x.OrderId);
        b.Entity<Credit>().ToTable(t => t.HasCheckConstraint("CK_Credit",
            "[Amount]>0 AND [DownPayment]>=0 AND [Months]>0 AND [AnnualRate]=25"));

        foreach (var entity in b.Model.GetEntityTypes())
        {
            foreach (var fk in entity.GetForeignKeys())
                fk.DeleteBehavior = DeleteBehavior.NoAction;
            foreach (var p in entity.GetProperties())
            {
                if (p.ClrType == typeof(decimal) && p.GetPrecision() is null)
                {
                    p.SetPrecision(18);
                    p.SetScale(2);
                }
                if (p.ClrType == typeof(string) && p.GetMaxLength() is null &&
                    p.Name is not ("DocumentJson" or "PhotoUrl"))
                    p.SetMaxLength(200);
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        foreach (var e in ChangeTracker.Entries())
            if (e.State is EntityState.Modified or EntityState.Deleted &&
                e.Entity is Order or OrderService or Credit or TradeIn)
                throw new InvalidOperationException("Проведённую сделку изменить нельзя.");
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }
}
