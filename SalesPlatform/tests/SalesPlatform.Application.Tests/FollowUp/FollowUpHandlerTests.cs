using Moq;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;
using SalesPlatform.Application.FollowUp.Commands;
using SalesPlatform.Application.FollowUp.Handlers;

namespace SalesPlatform.Application.Tests.FollowUp
{
    [TestFixture]
    public class FollowUpHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;
        private Mock<IFollowUpRepository> _repo = null!;
        private Mock<ILeadRepository> _leadRepo = null!;
        private CreateFollowUpHandler _createHandler = null!;
        private UpdateFollowUpHandler _updateHandler = null!;
        private MarkFollowUpCompletedHandler _markCompletedHandler = null!;
        private DeleteFollowUpHandler _deleteHandler = null!;
        private GetFollowUpByIdHandler _getByIdHandler = null!;
        private GetFollowUpsByLeadIdHandler _getByLeadIdHandler = null!;
        private GetPendingFollowUpsByEmployeeIdHandler _getPendingHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _repo = new Mock<IFollowUpRepository>();
            _leadRepo = new Mock<ILeadRepository>();

            _currentUser.SetupGet(x => x.EmployeeId).Returns(42);
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            _repo.Setup(x => x.Create(It.IsAny<Entities.FollowUp>())).ReturnsAsync(123L);

            _createHandler = new CreateFollowUpHandler(_currentUser.Object, _repo.Object);
            _updateHandler = new UpdateFollowUpHandler(_currentUser.Object, _repo.Object);
            _markCompletedHandler = new MarkFollowUpCompletedHandler(_currentUser.Object, _repo.Object);
            _deleteHandler = new DeleteFollowUpHandler(_currentUser.Object, _repo.Object);
            _getByIdHandler = new GetFollowUpByIdHandler(_currentUser.Object, _repo.Object);
            _getByLeadIdHandler = new GetFollowUpsByLeadIdHandler(_currentUser.Object, _repo.Object, _leadRepo.Object);
            _getPendingHandler = new GetPendingFollowUpsByEmployeeIdHandler(_currentUser.Object, _repo.Object);
        }

        [Test]
        public async Task CreateFollowUp_ReturnsId()
        {
            var command = new CreateFollowUpCommand(LeadId: 10, AssignedTo: 5, DueAt: DateTime.UtcNow.AddDays(2), Notes: "Call back");

            var result = await _createHandler.Handle(command);

            _repo.Verify(x => x.Create(It.Is<Entities.FollowUp>(f =>
                f.LeadId == 10 &&
                f.AssignedTo == 5 &&
                f.Notes == "Call back" &&
                f.CreatedAt != default
            )), Times.Once);

            Assert.That(result, Is.EqualTo(123L));
        }

        [Test]
        public void UpdateFollowUp_ThrowsIfNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.FollowUp?)null);
            var command = new UpdateFollowUpCommand(1, DateTime.UtcNow.AddDays(1));

            Assert.ThrowsAsync<InvalidOperationException>(() => _updateHandler.Handle(command));
        }

        [Test]
        public async Task MarkFollowUpCompleted_CallsRepo()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync(new Entities.FollowUp { Id = 1, LeadId = 10, AssignedTo = 42 });
            var command = new MarkFollowUpCompletedCommand(1, DateTime.UtcNow);

            await _markCompletedHandler.Handle(command);

            _repo.Verify(x => x.MarkCompleted(1, It.IsAny<DateTime>()), Times.Once);
        }

        [Test]
        public void DeleteFollowUp_ThrowsIfNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.FollowUp?)null);
            var command = new DeleteFollowUpCommand(1);

            Assert.ThrowsAsync<InvalidOperationException>(() => _deleteHandler.Handle(command));
        }

        [Test]
        public async Task GetFollowUpById_ReturnsFollowUp()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync(new Entities.FollowUp { Id = 1, LeadId = 10, AssignedTo = 42 });

            var result = await _getByIdHandler.Handle(new GetFollowUpByIdQuery(1));

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result!.Id, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task GetFollowUpsByLeadId_ReturnsList()
        {
            var list = new List<Entities.FollowUp>
            {
                new() { Id = 1, LeadId = 10, AssignedTo = 42 },
                new() { Id = 2, LeadId = 10, AssignedTo = 43 }
            };

            _leadRepo.Setup(x => x.GetById(10)).ReturnsAsync(new Entities.Lead() { Id = 10 });
            _repo.Setup(x => x.GetByLeadId(10)).ReturnsAsync(list);

            var result = await _getByLeadIdHandler.Handle(new GetFollowUpsByLeadIdQuery(10));

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.Any(f => f.AssignedTo == 42));
            });
        }

        [Test]
        public async Task GetPendingFollowUpsByEmployee_ReturnsList()
        {
            var list = new List<Entities.FollowUp>
            {
                new() { Id = 1, LeadId = 10, AssignedTo = 42, CompletedAt = null },
                new() { Id = 2, LeadId = 11, AssignedTo = 42, CompletedAt = null }
            };

            _repo.Setup(x => x.GetPendingByAssignedTo(42)).ReturnsAsync(list);

            var result = await _getPendingHandler.Handle(new GetPendingFollowUpsByEmployeeQuery(42));

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.All(f => f.CompletedAt == null));
            });
        }
    }
}