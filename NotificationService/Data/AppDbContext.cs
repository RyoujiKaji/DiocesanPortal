using NotificationService.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace NotificationService.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<NotificationJob> NotificationJobs => Set<NotificationJob>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<NotificationJob>(entity =>
            {
                entity.ToTable("notification_jobs");

                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id)
                    .HasMaxLength(36)
                    .HasDefaultValueSql("gen_random_uuid()::text")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.DedupeKey).IsRequired().HasMaxLength(200);
                entity.HasIndex(e => e.DedupeKey).IsUnique();

                entity.Property(e => e.TemplateCode).IsRequired().HasMaxLength(100);
                entity.Property(e => e.UserId).HasMaxLength(36);
                entity.Property(e => e.RecipientEmail).IsRequired().HasMaxLength(254);
                entity.Property(e => e.RecipientName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.PayloadJson).IsRequired().HasColumnType("jsonb");
                entity.Property(e => e.Status).IsRequired().HasMaxLength(32);
                entity.Property(e => e.CreatedAt).IsRequired();
                entity.Property(e => e.SentAt);
            });
        }
    }
}
