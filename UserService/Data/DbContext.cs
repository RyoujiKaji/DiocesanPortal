namespace UserService.Data
{
    using Microsoft.EntityFrameworkCore;
    using UserService.Data.Models;

    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<BaseUser> Users => Set<BaseUser>();
        public DbSet<ParticipantUser> Participants => Set<ParticipantUser>();
        public DbSet<VolunteerUser> Volunteers => Set<VolunteerUser>();
        public DbSet<StaffUser> Staff => Set<StaffUser>();
        public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Базовая таблица users (генерирует Id)
            modelBuilder.Entity<BaseUser>(entity =>
            {
                entity.UseTptMappingStrategy();

                entity.ToTable("users", table =>
                {
                    table.HasCheckConstraint( // Ограничение на обязательность vk_id для Staff
                        "ck_users_staff_vk_id",
                        "\"role\" <> 'Staff' OR \"vk_id\" IS NOT NULL");
                });

                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id)
                      .HasMaxLength(36)
                      .HasDefaultValueSql("gen_random_uuid()::text")
                      .ValueGeneratedOnAdd();

                entity.Property(e => e.Role)
                      .HasConversion<string>()
                      .HasMaxLength(20)
                      .IsRequired();

                entity.Property(e => e.FullName).HasMaxLength(150).IsRequired();
                entity.Property(e => e.Phone).HasMaxLength(18).IsRequired();
                entity.Property(e => e.Email).HasMaxLength(254).IsRequired();
                entity.HasIndex(e => e.Email).IsUnique();

                entity.Property(e => e.VkId).HasMaxLength(64);
                entity.Property(e => e.PasswordHash).IsRequired();
            });

            // Таблица participants (1:1 к users, ключи создаются автоматически)
            modelBuilder.Entity<ParticipantUser>(entity =>
            {
                entity.ToTable("participants");

                entity.Property(e => e.ParishOrSchool).HasMaxLength(200);
                entity.Property(e => e.Status)
                      .HasConversion<string>()
                      .HasMaxLength(32)
                      .IsRequired();
            });

            // Таблица volunteers
            modelBuilder.Entity<VolunteerUser>(entity =>
            {
                entity.ToTable("volunteers");

                entity.Property(e => e.ParishOrSchool).HasMaxLength(200);
                entity.Property(e => e.Status)
                      .HasConversion<string>()
                      .HasMaxLength(32)
                      .IsRequired();

                entity.Property(e => e.DobroRuId).HasMaxLength(32);
            });

            // Таблица staff
            modelBuilder.Entity<StaffUser>(entity =>
            {
                entity.ToTable("staff");

                entity.Property(e => e.Position)
                      .HasConversion<string>()
                      .HasMaxLength(40)
                      .IsRequired();

                entity.Property(e => e.Status)
                      .HasConversion<string>()
                      .HasMaxLength(20)
                      .IsRequired();

                entity.Property(e => e.Department).HasMaxLength(150).IsRequired();
            });

            // Таблица refresh_sessions
            modelBuilder.Entity<RefreshSession>(entity =>
            {
                entity.ToTable("refresh_sessions");

                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id)
                      .HasMaxLength(36)
                      .HasDefaultValueSql("gen_random_uuid()::text")
                      .ValueGeneratedOnAdd();

                entity.Property(e => e.UserId)
                      .HasMaxLength(36)
                      .IsRequired();

                entity.Property(e => e.TokenHash)
                      .HasMaxLength(128) // достаточно для SHA-256 в hex (64 символа) или base64
                      .IsRequired();

                // Уникальный индекс по token_hash для быстрого поиска при POST /auth/refresh
                entity.HasIndex(e => e.TokenHash).IsUnique();

                entity.Property(e => e.ExpiresAt).IsRequired();
                entity.Property(e => e.CreatedAt).IsRequired();

                // Связь 1:N к users с каскадным удалением сессий при удалении пользователя
                entity.HasOne(e => e.User)
                      .WithMany(u => u.RefreshSessions)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
