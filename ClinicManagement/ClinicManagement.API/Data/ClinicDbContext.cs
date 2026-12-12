
using ClinicManagement.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagement.Api.Data
{
    public class ClinicDbContext : DbContext
    {
        public ClinicDbContext(
            DbContextOptions<ClinicDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();

        public DbSet<Patient> Patients { get; set; }

        public DbSet<DoctorSchedule> DoctorSchedules { get; set; }

        public DbSet<AppointmentSlot> AppointmentSlots { get; set; }

        public DbSet<Appointment> Appointments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =========================================
            // DOCTOR SCHEDULES
            // =========================================

            modelBuilder.Entity<DoctorSchedule>(entity =>
            {
                entity.ToTable("DoctorSchedules", "dbo");

                entity.HasKey(e => e.ScheduleId);

                entity.Property(e => e.StartTime)
                    .HasColumnType("time(0)");

                entity.Property(e => e.EndTime)
                    .HasColumnType("time(0)");

                entity.Property(e => e.IsActive)
                    .HasDefaultValue(true);

                entity.Property(e => e.CreatedAt)
                    .HasColumnType("datetime2(0)")
                    .HasDefaultValueSql("SYSUTCDATETIME()")
                    .ValueGeneratedOnAdd();

                entity.HasIndex(e => new
                {
                    e.DoctorId,
                    e.DayOfWeek
                }).IsUnique();

                entity.HasOne(e => e.Doctor)
                    .WithMany()
                    .HasForeignKey(e => e.DoctorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // =========================================
            // APPOINTMENT SLOTS
            // =========================================

            modelBuilder.Entity<AppointmentSlot>(entity =>
            {
                entity.ToTable("AppointmentSlots", "dbo");

                entity.HasKey(e => e.SlotId);

                entity.Property(e => e.SlotDate)
                    .HasColumnType("date");

                entity.Property(e => e.StartTime)
                    .HasColumnType("time(0)");

                entity.Property(e => e.EndTime)
                    .HasColumnType("time(0)");

                entity.Property(e => e.Status)
                    .HasMaxLength(20)
                    .HasDefaultValue("Available");

                entity.Property(e => e.CreatedAt)
                    .HasColumnType("datetime2(0)")
                    .HasDefaultValueSql("SYSUTCDATETIME()")
                    .ValueGeneratedOnAdd();

                entity.HasIndex(e => new
                {
                    e.DoctorId,
                    e.SlotDate,
                    e.StartTime
                }).IsUnique();

                entity.HasOne(e => e.Doctor)
                    .WithMany()
                    .HasForeignKey(e => e.DoctorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // =========================================
            // APPOINTMENTS
            // =========================================

            modelBuilder.Entity<Appointment>(entity =>
            {
                entity.ToTable("Appointments", "dbo");

                entity.HasKey(e => e.AppointmentId);

                entity.Property(e => e.Status)
                    .HasMaxLength(20)
                    .HasDefaultValue("Booked");

                entity.Property(e => e.Reason)
                    .HasMaxLength(500);

                entity.Property(e => e.CancellationReason)
                    .HasMaxLength(500);

                entity.Property(e => e.BookedAt)
                    .HasColumnType("datetime2(0)")
                    .HasDefaultValueSql("SYSUTCDATETIME()")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.CancelledAt)
                    .HasColumnType("datetime2(0)");

                entity.Property(e => e.CompletedAt)
                    .HasColumnType("datetime2(0)");

                entity.HasOne(e => e.Slot)
                    .WithMany(e => e.Appointments)
                    .HasForeignKey(e => e.SlotId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Patient)
                    .WithMany()
                    .HasForeignKey(e => e.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.BookedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.BookedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.CancelledByUser)
                    .WithMany()
                    .HasForeignKey(e => e.CancelledByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.SlotId)
                    .IsUnique()
                    .HasFilter("[Status] <> 'Cancelled'");

                entity.HasIndex(e => new
                {
                    e.PatientId,
                    e.BookedAt
                });
            });

            // =========================================
            // USERS
            // =========================================

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users", "dbo");

                entity.HasKey(u => u.UserId);

                entity.Property(u => u.UserId)
                    .HasColumnName("UserId");

                entity.Property(u => u.FullName)
                    .HasColumnName("FullName")
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(u => u.Username)
                    .HasColumnName("UserName")
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(u => u.PasswordHash)
                    .HasColumnName("PasswordHash")
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(u => u.Role)
                    .HasColumnName("Role")
                    .IsRequired();

                entity.Property(u => u.IsActive)
                    .HasColumnName("isActive")
                    .IsRequired();

                entity.Property(u => u.CreatedAt)
                    .HasColumnName("CreatedDate")
                    .HasColumnType("datetime")
                    .IsRequired();

                entity.HasIndex(u => u.Username)
                    .IsUnique();
            });

            // =========================================
            // PATIENTS
            // =========================================

            modelBuilder.Entity<Patient>(entity =>
            {
                entity.ToTable("Patients", "dbo");

                entity.HasKey(p => p.PatientId);

                entity.Property(p => p.PatientId)
                    .UseIdentityColumn();

                entity.Property(p => p.PatientNumber)
                    .HasComputedColumnSql(
                        @"'PAT-' +
                        CASE
                            WHEN PatientId < 1000000
                            THEN RIGHT(
                                '000000' +
                                CONVERT(VARCHAR(10), PatientId), 6)
                            ELSE CONVERT(VARCHAR(10), PatientId)
                        END",
                        stored: true)
                    .IsUnicode(false);

                entity.HasIndex(p => p.PatientNumber)
                    .IsUnique();

                entity.Property(p => p.FullName)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(p => p.Gender)
                    .HasColumnType("tinyint");

                entity.Property(p => p.DateOfBirth)
                    .HasColumnType("date");

                entity.Property(p => p.AgeAtRegistration)
                    .HasColumnType("smallint");

                entity.Property(p => p.BloodGroup)
                    .HasMaxLength(5)
                    .IsUnicode(false);

                entity.Property(p => p.MobileNumber)
                    .HasMaxLength(15)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(p => p.AlternateMobileNumber)
                    .HasMaxLength(15)
                    .IsUnicode(false);

                entity.Property(p => p.Address)
                    .HasMaxLength(500);

                entity.Property(p => p.CreatedAt)
                    .HasColumnType("datetime2(0)")
                    .HasDefaultValueSql("SYSUTCDATETIME()");

                entity.Property(p => p.UpdatedAt)
                    .HasColumnType("datetime2(0)");

                entity.HasIndex(p => p.FullName);

                entity.HasIndex(p => p.MobileNumber);

                entity.HasOne(p => p.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(p => p.CreatedByUserId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(p => p.UpdatedByUser)
                    .WithMany()
                    .HasForeignKey(p => p.UpdatedByUserId)
                    .OnDelete(DeleteBehavior.NoAction);
            });
        }
    }
}
