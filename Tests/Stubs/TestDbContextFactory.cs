using At.luki0606.ClassPulse.Data;
using Microsoft.EntityFrameworkCore;

namespace At.luki0606.ClassPulse.Tests.Stubs
{
    /// <summary>
    /// Creates a new <see cref="AppDbContext"/> with the same options on each call, like the factory the app registers.
    /// </summary>
    internal sealed class TestDbContextFactory : IDbContextFactory<AppDbContext>
    {
        private readonly DbContextOptions<AppDbContext> _options;

        public TestDbContextFactory(DbContextOptions<AppDbContext> options)
        {
            _options = options;
        }

        public static TestDbContextFactory ForInMemoryDatabase()
        {
            return new TestDbContextFactory(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
        }

        public AppDbContext CreateDbContext()
        {
            return new AppDbContext(_options);
        }
    }
}
