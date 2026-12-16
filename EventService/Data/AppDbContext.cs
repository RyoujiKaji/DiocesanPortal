using EventService.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace EventService.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Event> Events => Set<Event>();
        public DbSet<Registration> Registrations => Set<Registration>();
        public DbSet<UserProjection> UserProjections => Set<UserProjection>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Event>(entity =>
            {
                entity.ToTable("events", table =>
                {
                    table.HasCheckConstraint(
                        "ck_events_participant_limit_non_negative",
                        "\"participant_limit\" >= 0");
                    table.HasCheckConstraint(
                        "ck_events_volunteer_limit_non_negative",
                        "\"volunteer_limit\" >= 0");
                });
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id)
                      .HasMaxLength(36)
                      .HasDefaultValueSql("gen_random_uuid()::text")
                      .ValueGeneratedOnAdd();

                entity.Property(e => e.Slug).HasMaxLength(200).IsRequired();
                entity.HasIndex(e => e.Slug).IsUnique();

                entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Description).HasMaxLength(4000).IsRequired();
                entity.Property(e => e.StartAt).IsRequired();
                entity.Property(e => e.EndAt).IsRequired();
                entity.Property(e => e.Format)
                      .HasConversion(
                          value => SnakeCaseEnumConverter.ToSnake(value),
                          value => SnakeCaseEnumConverter.FromSnake<EventFormat>(value))
                      .HasMaxLength(20)
                      .IsRequired();
                entity.Property(e => e.EventType)
                      .HasConversion(
                          value => SnakeCaseEnumConverter.ToSnake(value),
                          value => SnakeCaseEnumConverter.FromSnake<EventType>(value))
                      .HasMaxLength(40)
                      .IsRequired();
                entity.Property(e => e.Location).HasMaxLength(500).IsRequired();
                entity.Property(e => e.ParticipantLimit).IsRequired();
                entity.Property(e => e.VolunteerLimit).IsRequired();
                entity.Property(e => e.RequireParticipantModeration).IsRequired();
                entity.Property(e => e.VolunteerRecruitmentOpen).IsRequired();
                entity.Property(e => e.CreatedAt).IsRequired();
                entity.Property(e => e.UpdatedAt).IsRequired();

                entity.HasIndex(e => e.StartAt);

                entity.HasMany(e => e.Registrations)
                      .WithOne(r => r.Event)
                      .HasForeignKey(r => r.EventId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Registration>(entity =>
            {
                entity.ToTable("registrations");
                entity.HasKey(r => r.Id);
                entity.Property(r => r.Id)
                      .HasMaxLength(36)
                      .HasDefaultValueSql("gen_random_uuid()::text")
                      .ValueGeneratedOnAdd();
                entity.Property(r => r.EventId).HasMaxLength(36).IsRequired();
                entity.Property(r => r.UserId).HasMaxLength(36).IsRequired();
                entity.Property(r => r.Role)
                      .HasConversion(
                          value => SnakeCaseEnumConverter.ToSnake(value),
                          value => SnakeCaseEnumConverter.FromSnake<RegistrationRole>(value))
                      .HasMaxLength(20)
                      .IsRequired();
                entity.Property(r => r.Status)
                      .HasConversion(
                          value => SnakeCaseEnumConverter.ToSnake(value),
                          value => SnakeCaseEnumConverter.FromSnake<RegistrationStatus>(value))
                      .HasMaxLength(20)
                      .IsRequired();
                entity.Property(r => r.CreatedAt).IsRequired();
                entity.Property(r => r.UpdatedAt).IsRequired();

                entity.HasOne(r => r.Event)
                      .WithMany(e => e.Registrations)
                      .HasForeignKey(r => r.EventId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(r => new { r.EventId, r.Status });
            });

            modelBuilder.Entity<UserProjection>(entity =>
            {
                entity.ToTable("user_projections");
                entity.HasKey(p => p.UserId);
                entity.Property(p => p.UserId).HasMaxLength(36).IsRequired();
                entity.Property(p => p.FullName).HasMaxLength(150).IsRequired();
                entity.Property(p => p.Email).HasMaxLength(254).IsRequired();
                entity.Property(p => p.Role).HasMaxLength(20).IsRequired();
                entity.Property(p => p.UpdatedAt).IsRequired();
            });
        }
    }
}