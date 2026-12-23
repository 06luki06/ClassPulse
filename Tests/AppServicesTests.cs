using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace At.luki0606.ClassPulse.Tests
{
    [TestFixture]
    internal sealed class AppServicesTests
    {
        // The file is never opened: building the provider and creating contexts does not connect.
        private static readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"classpulse_test_{Guid.NewGuid()}.db");

        [Test]
        public void Build_WithScopeValidation_DoesNotThrow()
        {
            Assert.That(() =>
            {
                using ServiceProvider provider = AppServices.Build(_databasePath);
            }, Throws.Nothing);
        }

        [Test]
        public void Build_DbContextFactory_CreatesNewContextForEachCall()
        {
            using ServiceProvider provider = AppServices.Build(_databasePath);
            IDbContextFactory<AppDbContext> factory = provider.GetRequiredService<IDbContextFactory<AppDbContext>>();

            using AppDbContext first = factory.CreateDbContext();
            using AppDbContext second = factory.CreateDbContext();

            Assert.That(second, Is.Not.SameAs(first));
        }

        [Test]
        public void Build_Services_AreSingletonsFromRootProvider()
        {
            using ServiceProvider provider = AppServices.Build(_databasePath);

            IClassService firstClassService = provider.GetRequiredService<IClassService>();
            IClassService secondClassService = provider.GetRequiredService<IClassService>();
            IAssessmentService firstAssessmentService = provider.GetRequiredService<IAssessmentService>();
            IAssessmentService secondAssessmentService = provider.GetRequiredService<IAssessmentService>();

            Assert.That(secondClassService, Is.SameAs(firstClassService));
            Assert.That(secondAssessmentService, Is.SameAs(firstAssessmentService));
        }

        [Test]
        public void Build_WithSemicolonInDatabasePath_PreservesFullPathInConnectionString()
        {
            string specialPath = Path.Combine(Path.GetTempPath(), $"class;pulse_{Guid.NewGuid()}.db");

            using ServiceProvider provider = AppServices.Build(specialPath);
            IDbContextFactory<AppDbContext> factory = provider.GetRequiredService<IDbContextFactory<AppDbContext>>();
            using AppDbContext dbContext = factory.CreateDbContext();

            Assert.That(dbContext.Database.GetConnectionString(), Does.Contain(specialPath));
        }
    }
}
