using Microsoft.EntityFrameworkCore;
using ReservationService.Models;

namespace ReservationService.Data;

public class ReservationsDbContext : DbContext
{
    public ReservationsDbContext(DbContextOptions<ReservationsDbContext> options)
        : base(options)
    {
    }

    public DbSet<EquipmentType> EquipmentTypes => Set<EquipmentType>();
    public DbSet<Laboratory> Laboratories => Set<Laboratory>();
    public DbSet<Equipment> Equipments => Set<Equipment>();
    public DbSet<EquipmentOperatingHours> EquipmentOperatingHours => Set<EquipmentOperatingHours>();
    public DbSet<EquipmentUnavailability> EquipmentUnavailabilities => Set<EquipmentUnavailability>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<EquipmentApprover> EquipmentApprovers => Set<EquipmentApprover>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // wiki: TIMESTAMP
        configurationBuilder.Properties<DateTime>().HaveColumnType("timestamp without time zone");

        // wiki: Status VARCHAR(20)
        configurationBuilder.Properties<ReservationStatus>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // EquipmentType – UNIQUE: Name
        modelBuilder.Entity<EquipmentType>().ToTable("EquipmentType");
        modelBuilder.Entity<EquipmentType>().HasIndex(t => t.Name).IsUnique();

        // Laboratory
        modelBuilder.Entity<Laboratory>().ToTable("Laboratory");

        // Equipment – UNIQUE: InventoryNumber, FK: TypeID, LaboratoryID
        modelBuilder.Entity<Equipment>().ToTable("Equipment");
        modelBuilder.Entity<Equipment>().HasIndex(e => e.InventoryNumber).IsUnique();
        modelBuilder.Entity<Equipment>()
            .HasOne<EquipmentType>().WithMany().HasForeignKey(e => e.TypeID)
            .OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Equipment>()
            .HasOne<Laboratory>().WithMany().HasForeignKey(e => e.LaboratoryID)
            .OnDelete(DeleteBehavior.NoAction);

        // EquipmentOperatingHours – FK: EquipmentID, UNIQUE: EquipmentID + DayOfWeek, CHECK: StartTime < EndTime
        modelBuilder.Entity<EquipmentOperatingHours>().ToTable("EquipmentOperatingHours", t =>
            t.HasCheckConstraint("CK_EquipmentOperatingHours_Time", "\"StartTime\" < \"EndTime\""));
        modelBuilder.Entity<EquipmentOperatingHours>()
            .HasIndex(h => new { h.EquipmentID, h.DayOfWeek }).IsUnique();
        modelBuilder.Entity<EquipmentOperatingHours>()
            .HasOne<Equipment>().WithMany().HasForeignKey(h => h.EquipmentID)
            .OnDelete(DeleteBehavior.NoAction);

        // EquipmentUnavailability – FK: EquipmentID, CHECK: Start < End
        modelBuilder.Entity<EquipmentUnavailability>().ToTable("EquipmentUnavailability", t =>
            t.HasCheckConstraint("CK_EquipmentUnavailability_Time", "\"Start\" < \"End\""));
        modelBuilder.Entity<EquipmentUnavailability>()
            .HasOne<Equipment>().WithMany().HasForeignKey(u => u.EquipmentID)
            .OnDelete(DeleteBehavior.NoAction);

        // Reservation – FK: EquipmentID, CHECK: Start < End (UserID a ApprovedBy bez FK)
        modelBuilder.Entity<Reservation>().ToTable("Reservation", t =>
            t.HasCheckConstraint("CK_Reservation_Time", "\"Start\" < \"End\""));
        modelBuilder.Entity<Reservation>()
            .HasOne<Equipment>().WithMany().HasForeignKey(r => r.EquipmentID)
            .OnDelete(DeleteBehavior.NoAction);
        
        // EquipmentApprover – složený PK (wiki), UserID je logický odkaz do Auth DB
        modelBuilder.Entity<EquipmentApprover>().ToTable("EquipmentApprover");
        modelBuilder.Entity<EquipmentApprover>().HasKey(a => new { a.EquipmentID, a.UserID });

        // OutboxMessages – technická tabulka pro události
        modelBuilder.Entity<OutboxMessage>().ToTable("OutboxMessages");}
}