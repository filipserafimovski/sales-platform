using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Application.NoCallList.Handlers;
using SalesPlatform.Application.NoCallList.Queries;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Redis;

namespace SalesPlatform.Application.Tests.NoCallList
{
    [TestFixture]
    public class NoCallListHandlerTests
    {
        private Mock<ICurrentUser> _currentUser = null!;

        private Mock<IRepository> _repo = null!;
        private Mock<INoCallListRepository> _nclRepo = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            _repo = new Mock<IRepository>();
            _nclRepo = new Mock<INoCallListRepository>();
            _repo.SetupGet(x => x.NoCallList).Returns(_nclRepo.Object);
        }

        [Test]
        public async Task AddContactToNCL_Succeeds()
        {
            _currentUser.Setup(x => x.EmployeeId).Returns(2);
            _nclRepo
                .Setup(x => x.AddContactEntry(5, "Threat", 2, CancellationToken.None))
                .ReturnsAsync(101L);

            var command = new AddNoCallListEntryCommand(5, null, "Threat");
            var handler = new AddNoCallListEntryHandler(
                new Mock<ILogger<AddNoCallListEntryHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                new NoOpCache()
            );

            var id = await handler.Handle(command, CancellationToken.None);

            Assert.That(id, Is.EqualTo(101L));
        }

        [Test]
        public void RemoveNCL_ThrowsIfNonAdmin()
        {
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.SalesRep);

            var handler = new HardDeleteNoCallListEntryHandler(
                new Mock<ILogger<HardDeleteNoCallListEntryHandler>>().Object,
                _repo.Object,
                _currentUser.Object,
                new NoOpCache()
            );
            var command = new HardDeleteNoCallListEntryCommand(101);

            Assert.ThrowsAsync<ForbiddenException>(() =>
                handler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public async Task CheckContactOnNCL_Succeeds()
        {
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.SalesRep);
            _nclRepo.Setup(x => x.IsContactBlocked(5, CancellationToken.None).Result).Returns(true);

            var handler = new CheckContactNoCallHandler(
                new Mock<ILogger<CheckContactNoCallHandler>>().Object,
                _repo.Object
            );
            var command = new CheckContactNoCallQuery(5);

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task CheckCompanyOnNCL_Succeeds()
        {
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.SalesRep);
            _nclRepo.Setup(x => x.IsCompanyBlocked(5, CancellationToken.None).Result).Returns(true);

            var handler = new CheckCompanyNoCallHandler(
                new Mock<ILogger<CheckCompanyNoCallHandler>>().Object,
                _repo.Object
            );
            var command = new CheckCompanyNoCallQuery(5);

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task RemoveExpiringNcl_RemovesExpiredEntries_AndInvalidatesCache()
        {
            var cache = new Mock<Abstractions.Caching.ICache>();

            var handler = new RemoveExpiringNclHandler(
                new Mock<ILogger<RemoveExpiringNclHandler>>().Object,
                _repo.Object,
                cache.Object
            );

            await handler.Handle(new RemoveExpiringNclCommand(), CancellationToken.None);

            _nclRepo.Verify(x => x.RemoveExpiringToday(CancellationToken.None), Times.Once);
            cache.Verify(
                x => x.RemoveByPrefixAsync(CacheKeys.NoCallList, CancellationToken.None),
                Times.Once
            );
        }
    }
}
