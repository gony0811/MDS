using Microsoft.EntityFrameworkCore;
using MDS.Data.Entity;

namespace MDS.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Measure> Measures { get; set; }
        public DbSet<Entity.Device> Devices { get; set; }
        public DbSet<MotionDeviceDetail> MotionDeviceDetails { get; set; }
        public DbSet<Axis> Axes { get; set; }
        public DbSet<MotionPosition> MotionPositions { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Measure>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired();
                entity.Property(e => e.MeasureResult)
                      .HasConversion<string>();
                entity.Ignore(e => e.MeasureResultString);
            });

            modelBuilder.Entity<Entity.Device>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired();
                entity.Property(e => e.DeviceType).HasConversion<string>();
                entity.HasOne(e => e.MotionDeviceDetail)
                      .WithOne(e => e.Device)
                      .HasForeignKey<MotionDeviceDetail>(e => e.DeviceId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<MotionDeviceDetail>(entity =>
            {
                entity.HasKey(e => e.DeviceId);
                entity.Property(e => e.MotionDeviceType).HasConversion<string>();
                entity.HasMany(e => e.Axes)
                      .WithOne(e => e.ParentDevice)
                      .HasForeignKey(e => e.ParentDeviceId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Axis>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired();
                entity.Property(e => e.Unit).HasConversion<string>();
                entity.HasMany(e => e.Positions)
                      .WithOne(e => e.Axis)
                      .HasForeignKey(e => e.AxisId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<MotionPosition>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired();
            });
        }
    }
}
