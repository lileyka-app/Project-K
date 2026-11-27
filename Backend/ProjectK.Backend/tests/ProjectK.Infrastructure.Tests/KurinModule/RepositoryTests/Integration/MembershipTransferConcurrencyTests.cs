using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Exceptions;
using ProjectK.Infrastructure.Persistence;
using ProjectK.Infrastructure.Persistence.Interceptors;
using InfraUnitOfWork = ProjectK.Infrastructure.Persistence.UnitOfWork;

namespace ProjectK.Infrastructure.Tests.KurinModule.RepositoryTests.Integration;

/// <summary>Two answers to one request read it while it was open; only the first is saved.</summary>
public class MembershipTransferConcurrencyTests
{
    [Fact]
    public async Task TheSecondOfTwoAnswersGivenAtOnce_IsRefused()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().AddAppDbContextInterceptors()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var request = new MembershipTransfer
        {
            MemberKey = Guid.NewGuid(),
            FromKurinKey = Guid.NewGuid(),
            ToKurinKey = Guid.NewGuid(),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(14)
        };
        await using (var seed = new AppDbContext(options))
        {
            seed.MembershipTransfers.Add(request);
            await seed.SaveChangesAsync();
        }

        await using var approving = new AppDbContext(options);
        await using var declining = new AppDbContext(options);
        var approve = new InfraUnitOfWork(approving);
        var decline = new InfraUnitOfWork(declining);
        var approved = (await approve.MembershipTransfers.GetAsync(request.MembershipTransferKey))!;
        var declined = (await decline.MembershipTransfers.GetAsync(request.MembershipTransferKey))!;

        approved.Close(MembershipTransferStatus.Approved, DateTime.UtcNow, null);
        await approve.SaveChangesAsync();
        declined.Close(MembershipTransferStatus.Declined, DateTime.UtcNow, null);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => decline.SaveChangesAsync());
        await using var check = new AppDbContext(options);
        Assert.Equal(MembershipTransferStatus.Approved, (await check.MembershipTransfers.SingleAsync()).Status);
    }
}
