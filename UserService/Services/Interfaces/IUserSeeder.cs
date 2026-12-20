namespace UserService.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;

    public interface IUserSeeder
    {
        Task SeedAsync(CancellationToken cancellationToken = default);
    }
}
