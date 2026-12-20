namespace VolunteerService.Data
{
    using Microsoft.EntityFrameworkCore;
    using VolunteerService.Data.Models;

    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<VolunteerProfile> VolunteerProfiles => Set<VolunteerProfile>();
        public DbSet<Reward> Rewards => Set<Reward>();
        public DbSet<RewardRequest> RewardRequests => Set<RewardRequest>();
        public DbSet<HourTransaction> HourTransactions => Set<HourTransaction>();
        public DbSet<UserProjection> UserProjections => Set<UserProjection>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<VolunteerProfile>(entity =>
            {
                entity.ToTable("volunteer_profiles", table =>
                {
                    table.HasCheckConstraint(
                        "ck_volunteer_profiles_points_balance_nonneg",
                        "\"points_balance\" >= 0");
                });
                entity.HasKey(e => e.UserId);
                entity.Property(e => e.UserId)
                    .HasMaxLength(36)
                    .ValueGeneratedNever();
                entity.Property(e => e.TotalHours)
                    .HasColumnType("numeric")
                    .IsRequired();
                entity.Property(e => e.PointsBalance)
                    .IsRequired();
                entity.Property(e => e.UpdatedAt).IsRequired();
            });

            modelBuilder.Entity<Reward>(entity =>
            {
                entity.ToTable("rewards");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id)
                    .HasMaxLength(36)
                    .HasDefaultValueSql("gen_random_uuid()::text")
                    .ValueGeneratedOnAdd();
                entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Description).HasMaxLength(1000).IsRequired();
                entity.Property(e => e.CostPoints).IsRequired();
                entity.Property(e => e.ImageUrl).HasMaxLength(500);
                entity.Property(e => e.Available).IsRequired();

                entity.HasData(
                    new Reward
                    {
                        Id = "11111111-1111-1111-1111-111111111101",
                        Title = "Икона ручной работы",
                        Description = "Небольшая печатная икона в деревянной рамке.",
                        CostPoints = 200,
                        ImageUrl = null,
                        Available = true
                    },
                    new Reward
                    {
                        Id = "11111111-1111-1111-1111-111111111102",
                        Title = "Книга «Жития святых»",
                        Description = "Подарочное издание в твёрдом переплёте.",
                        CostPoints = 80,
                        ImageUrl = null,
                        Available = true
                    },
                    new Reward
                    {
                        Id = "11111111-1111-1111-1111-111111111103",
                        Title = "Паломническая поездка",
                        Description = "Однодневная поездка по святым местам (требует набора группы).",
                        CostPoints = 500,
                        ImageUrl = null,
                        Available = false
                    });
            });

            modelBuilder.Entity<RewardRequest>(entity =>
            {
                entity.ToTable("reward_requests");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id)
                    .HasMaxLength(36)
                    .HasDefaultValueSql("gen_random_uuid()::text")
                    .ValueGeneratedOnAdd();
                entity.Property(e => e.UserId).HasMaxLength(36).IsRequired();
                entity.Property(e => e.RewardId).HasMaxLength(36).IsRequired();
                entity.Property(e => e.CostPoints).IsRequired();
                entity.Property(e => e.Status)
                    .HasConversion<string>()
                    .HasMaxLength(32)
                    .IsRequired();
                entity.Property(e => e.RecipientEmail).HasMaxLength(254).IsRequired();
                entity.Property(e => e.RecipientName).HasMaxLength(200).IsRequired();
                entity.Property(e => e.CreatedAt).IsRequired();
                entity.Property(e => e.UpdatedAt).IsRequired();

                entity.HasOne(e => e.Reward)
                    .WithMany(r => r.Requests)
                    .HasForeignKey(e => e.RewardId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.Status);
            });

            modelBuilder.Entity<HourTransaction>(entity =>
            {
                entity.ToTable("hour_transactions");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id)
                    .HasMaxLength(36)
                    .HasDefaultValueSql("gen_random_uuid()::text")
                    .ValueGeneratedOnAdd();
                entity.Property(e => e.UserId).HasMaxLength(36).IsRequired();
                entity.Property(e => e.EventId).HasMaxLength(36);
                entity.Property(e => e.Type)
                    .HasConversion<string>()
                    .HasMaxLength(32)
                    .IsRequired();
                entity.Property(e => e.Hours)
                    .HasColumnType("numeric")
                    .IsRequired();
                entity.Property(e => e.Points).IsRequired();
                entity.Property(e => e.Note).HasMaxLength(500).IsRequired();
                entity.Property(e => e.RelatedRewardRequestId).HasMaxLength(36);
                entity.Property(e => e.CreatedAt).IsRequired();

                entity.HasOne(e => e.Profile)
                    .WithMany(p => p.Transactions)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.RelatedRewardRequest)
                    .WithMany(r => r.RelatedTransactions)
                    .HasForeignKey(e => e.RelatedRewardRequestId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.CreatedAt);
            });

            modelBuilder.Entity<UserProjection>(entity =>
            {
                entity.ToTable("user_projections");
                entity.HasKey(e => e.UserId);
                entity.Property(e => e.UserId)
                    .HasMaxLength(36)
                    .ValueGeneratedNever()
                    .IsRequired();
                entity.Property(e => e.FullName).HasMaxLength(150).IsRequired();
                entity.Property(e => e.Email).HasMaxLength(254).IsRequired();
            });
        }
    }
}
