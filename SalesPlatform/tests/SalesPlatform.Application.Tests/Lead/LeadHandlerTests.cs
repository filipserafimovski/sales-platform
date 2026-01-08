using Moq;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Queries;
using SalesPlatform.Application.Lead.Handlers;
using SalesPlatform.Application.Lead.Commands;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Tests.Lead
{
    [TestFixture]
    public class LeadHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;
        private Mock<ILeadRepository> _repo = null!;
        private CreateLeadHandler _createHandler = null!;
        private UpdateLeadStatusHandler _updateHandler = null!;
        private DeleteLeadHandler _deleteHandler = null!;
        private GetLeadByIdHandler _getByIdHandler = null!;
        private GetLeadsByContactIdHandler _getByContactIdHandler = null!;
        private GetLeadsBySalesRepIdHandler _getBySalesRepIdHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            _repo = new Mock<ILeadRepository>();
            _repo.Setup(x => x.Create(It.IsAny<Entities.Lead>())).ReturnsAsync(101L);

            _createHandler = new CreateLeadHandler(_currentUser.Object, _repo.Object);
            _updateHandler = new UpdateLeadStatusHandler(_currentUser.Object, _repo.Object);
            _deleteHandler = new DeleteLeadHandler(_currentUser.Object, _repo.Object);
            _getByIdHandler = new GetLeadByIdHandler(_currentUser.Object, _repo.Object);
            _getByContactIdHandler = new GetLeadsByContactIdHandler(_currentUser.Object, _repo.Object);
            _getBySalesRepIdHandler = new GetLeadsBySalesRepIdHandler(_currentUser.Object, _repo.Object);
        }

        [Test]
        public async Task CreateLead_ReturnsId()
        {
            var command = new CreateLeadCommand(ContactId: 5, SalesRepId: 2, Status: LeadStatus.New);

            var result = await _createHandler.Handle(command);

            _repo.Verify(x => x.Create(It.Is<Entities.Lead>(l =>
                l.ContactId == 5 &&
                l.SalesRepId == 2 &&
                l.Status == LeadStatus.New &&
                l.CreatedAt != default
            )), Times.Once);

            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public async Task UpdateLeadStatus_CallsRepo()
        {
            var lead = new Entities.Lead { Id = 1, ContactId = 5, SalesRepId = 2, Status = LeadStatus.New };
            _repo.Setup(x => x.GetById(1)).ReturnsAsync(lead);

            var command = new UpdateLeadStatusCommand(1, LeadStatus.Won);
            await _updateHandler.Handle(command);

            _repo.Verify(x => x.UpdateStatus(1, LeadStatus.Won), Times.Once);
        }

        [Test]
        public void DeleteLead_ThrowsIfNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Lead?)null);
            var command = new DeleteLeadCommand(1);

            Assert.ThrowsAsync<InvalidOperationException>(() => _deleteHandler.Handle(command));
        }

        [Test]
        public async Task GetLeadById_ReturnsLead()
        {
            var lead = new Entities.Lead { Id = 1, ContactId = 5, SalesRepId = 2, Status = LeadStatus.New };
            _repo.Setup(x => x.GetById(1)).ReturnsAsync(lead);

            var result = await _getByIdHandler.Handle(new GetLeadByIdQuery(1));

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Id, Is.EqualTo(1));
        }

        [Test]
        public async Task GetLeadsByContactId_ReturnsList()
        {
            var list = new List<Entities.Lead>
            {
                new() { Id = 1, ContactId = 5, SalesRepId = 2, Status = LeadStatus.New },
                new() { Id = 2, ContactId = 5, SalesRepId = 3, Status = LeadStatus.Contacted }
            };

            _repo.Setup(x => x.GetByContactId(5)).ReturnsAsync(list);

            var result = await _getByContactIdHandler.Handle(new GetLeadsByContactIdQuery(5));

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.Any(l => l.SalesRepId == 2));
            });
        }

        [Test]
        public async Task GetLeadsBySalesRepId_ReturnsList()
        {
            var list = new List<Entities.Lead>
            {
                new() { Id = 1, ContactId = 5, SalesRepId = 2, Status = LeadStatus.New },
                new() { Id = 2, ContactId = 6, SalesRepId = 2, Status = LeadStatus.Contacted }
            };

            _repo.Setup(x => x.GetBySalesRepId(2)).ReturnsAsync(list);

            var result = await _getBySalesRepIdHandler.Handle(new GetLeadsBySalesRepIdQuery(2));

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.All(l => l.SalesRepId == 2));
            });
        }
    }
}