using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Commands;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Handlers;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.FollowUps
{
    [TestFixture]
    public class FollowUpHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;

        private Mock<IRepository> _repo = null!;
        private Mock<IFollowUpRepository> _followUpRepo = null!;
        private Mock<ILeadRepository> _leadRepo = null!;
        private Mock<IEmployeeRepository> _employeeRepo = null!;
        private Mock<IContactRepository> _contactRepo = null!;
        private Mock<INoCallListRepository> _nclRepo = null!;
        private Mock<IOrderRepository> _orderRepo = null!;

        private CreateFollowUpHandler _createHandler = null!;
        private UpdateFollowUpHandler _updateHandler = null!;
        private MarkFollowUpCompletedHandler _markCompletedHandler = null!;
        private SoftDeleteFollowUpHandler _deleteHandler = null!;
        private GetFollowUpByIdHandler _getByIdHandler = null!;
        private GetFollowUpsByLeadIdHandler _getByLeadIdHandler = null!;
        private GetPendingFollowUpsByEmployeeIdHandler _getPendingHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();

            _currentUser.SetupGet(x => x.EmployeeId).Returns(42);
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            _repo = new Mock<IRepository>();
            _followUpRepo = new Mock<IFollowUpRepository>();
            _leadRepo = new Mock<ILeadRepository>();
            _employeeRepo = new Mock<IEmployeeRepository>();
            _contactRepo = new Mock<IContactRepository>();
            _nclRepo = new Mock<INoCallListRepository>();
            _orderRepo = new Mock<IOrderRepository>();

            _repo.SetupGet(x => x.FollowUps).Returns(_followUpRepo.Object);
            _repo.SetupGet(x => x.Leads).Returns(_leadRepo.Object);
            _repo.SetupGet(x => x.Employees).Returns(_employeeRepo.Object);
            _repo.SetupGet(x => x.Contacts).Returns(_contactRepo.Object);
            _repo.SetupGet(x => x.NoCallList).Returns(_nclRepo.Object);
            _repo.SetupGet(x => x.Orders).Returns(_orderRepo.Object);

            _followUpRepo
                .Setup(x => x.Create(It.IsAny<FollowUp>(), CancellationToken.None))
                .ReturnsAsync(123L);
            _orderRepo
                .Setup(x => x.Create(It.IsAny<Order>(), CancellationToken.None))
                .ReturnsAsync(222L);

            _createHandler = new CreateFollowUpHandler(
                new Mock<ILogger<CreateFollowUpHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _updateHandler = new UpdateFollowUpHandler(
                new Mock<ILogger<UpdateFollowUpHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _markCompletedHandler = new MarkFollowUpCompletedHandler(
                new Mock<ILogger<MarkFollowUpCompletedHandler>>().Object,
                _currentUser.Object,
                MockHelpers.MockUnitOfWork(),
                _repo.Object
            );
            _deleteHandler = new SoftDeleteFollowUpHandler(
                new Mock<ILogger<SoftDeleteFollowUpHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getByIdHandler = new GetFollowUpByIdHandler(
                new Mock<ILogger<GetFollowUpByIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getByLeadIdHandler = new GetFollowUpsByLeadIdHandler(
                new Mock<ILogger<GetFollowUpsByLeadIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getPendingHandler = new GetPendingFollowUpsByEmployeeIdHandler(
                new Mock<ILogger<GetPendingFollowUpsByEmployeeIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
        }

        [Test]
        public async Task CreateFollowUp_ReturnsId()
        {
            _leadRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(
                    new Lead()
                    {
                        Id = 10,
                        Status = LeadStatus.Contacted,
                        CreatedAt = DateTime.UtcNow,
                        SalesRepId = 7,
                    }
                );
            _employeeRepo
                .Setup(x => x.GetById(5, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 5,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 1,
                    }
                );
            _employeeRepo
                .Setup(x => x.GetById(7, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 7,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 1,
                    }
                );
            var command = new CreateFollowUpCommand(
                LeadId: 10,
                AssignedTo: 5,
                DueAt: DateTime.UtcNow.AddDays(2),
                Notes: "Call back"
            );

            var result = await _createHandler.Handle(command, CancellationToken.None);

            _followUpRepo.Verify(
                x =>
                    x.Create(
                        It.Is<FollowUp>(f =>
                            f.LeadId == 10
                            && f.AssignedTo == 5
                            && f.Notes == "Call back"
                            && f.CreatedAt != default
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );

            Assert.That(result, Is.EqualTo(123L));
        }

        [Test]
        public void CreateFollowUp_ThrowsForCrossTeamAssignee()
        {
            _leadRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(
                    new Lead
                    {
                        Id = 10,
                        Status = LeadStatus.Contacted,
                        CreatedAt = DateTime.UtcNow,
                        SalesRepId = 7,
                    }
                );
            _employeeRepo
                .Setup(x => x.GetById(5, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 5,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 2,
                    }
                );
            _employeeRepo
                .Setup(x => x.GetById(7, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 7,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 1,
                    }
                );

            var command = new CreateFollowUpCommand(
                LeadId: 10,
                AssignedTo: 5,
                DueAt: DateTime.UtcNow.AddDays(2),
                Notes: "Call back"
            );

            Assert.ThrowsAsync<BusinessRuleException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public void UpdateFollowUp_ThrowsIfNotFound()
        {
            _followUpRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((FollowUp?)null);
            var command = new UpdateFollowUpCommand(1, DateTime.UtcNow.AddDays(1));

            Assert.ThrowsAsync<NotFoundException>(() =>
                _updateHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public void SoftDeleteFollowUp_ThrowsIfNotFound()
        {
            _followUpRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((FollowUp?)null);
            var command = new SoftDeleteFollowUpCommand(1);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _deleteHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public async Task SoftDeleteFollowUp_Deletes_WhenAdmin()
        {
            _followUpRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(
                    new FollowUp
                    {
                        Id = 1,
                        LeadId = 10,
                        AssignedTo = 7,
                    }
                );
            _leadRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(new Lead { Id = 10, SalesRepId = 8 });
            _followUpRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(1);

            await _deleteHandler.Handle(new SoftDeleteFollowUpCommand(1), CancellationToken.None);

            _followUpRepo.Verify(x => x.SoftDelete(1, CancellationToken.None), Times.Once);
        }

        [Test]
        public async Task SoftDeleteFollowUp_Deletes_WhenAssignedSalesRep()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(7);
            _followUpRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(
                    new FollowUp
                    {
                        Id = 1,
                        LeadId = 10,
                        AssignedTo = 7,
                    }
                );
            _leadRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(new Lead { Id = 10, SalesRepId = 8 });
            _followUpRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(1);

            await _deleteHandler.Handle(new SoftDeleteFollowUpCommand(1), CancellationToken.None);

            _followUpRepo.Verify(x => x.SoftDelete(1, CancellationToken.None), Times.Once);
        }

        [Test]
        public async Task SoftDeleteFollowUp_Deletes_WhenLeadOwner()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(8);
            _followUpRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(
                    new FollowUp
                    {
                        Id = 1,
                        LeadId = 10,
                        AssignedTo = 7,
                    }
                );
            _leadRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(new Lead { Id = 10, SalesRepId = 8 });
            _followUpRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(1);

            await _deleteHandler.Handle(new SoftDeleteFollowUpCommand(1), CancellationToken.None);

            _followUpRepo.Verify(x => x.SoftDelete(1, CancellationToken.None), Times.Once);
        }

        [Test]
        public void SoftDeleteFollowUp_Throws_WhenUnauthorized()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(99);
            _followUpRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(
                    new FollowUp
                    {
                        Id = 1,
                        LeadId = 10,
                        AssignedTo = 7,
                    }
                );
            _leadRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(new Lead { Id = 10, SalesRepId = 8 });

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _deleteHandler.Handle(new SoftDeleteFollowUpCommand(1), CancellationToken.None)
            );

            _followUpRepo.Verify(
                x => x.SoftDelete(It.IsAny<long>(), CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public async Task GetFollowUpById_ReturnsFollowUp()
        {
            _followUpRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(new FollowUp { Id = 1 });
            _followUpRepo
                .Setup(x => x.GetDtoById(1, CancellationToken.None))
                .ReturnsAsync(new FollowUpDto { Id = 1 });

            var result = await _getByIdHandler.Handle(
                new GetFollowUpByIdQuery(1),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Id, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task GetFollowUpsByLeadId_ReturnsList()
        {
            var list = new List<FollowUpDto>
            {
                new() { Id = 1 },
                new() { Id = 2 },
            };

            _leadRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(
                    new Lead()
                    {
                        Id = 10,
                        Status = LeadStatus.Contacted,
                        CreatedAt = DateTime.UtcNow,
                    }
                );

            _followUpRepo
                .Setup(x => x.GetByLeadId(10, 1, 50, CancellationToken.None))
                .ReturnsAsync(new PagedResult<FollowUpDto>(list, 1, 50, list.Count));

            var result = await _getByLeadIdHandler.Handle(
                new GetFollowUpsByLeadIdQuery(10, 1, 50),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(2));
            });
        }

        [Test]
        public async Task GetPendingFollowUpsByEmployee_ReturnsList()
        {
            var list = new List<FollowUpDto>
            {
                new() { Id = 1, CompletedAt = null },
                new() { Id = 2, CompletedAt = null },
            };

            _followUpRepo
                .Setup(x => x.GetPendingByAssignedTo(42, 1, 50, null, null, CancellationToken.None))
                .ReturnsAsync(new PagedResult<FollowUpDto>(list, 1, 50, list.Count));
            _employeeRepo
                .Setup(x => x.GetById(42, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 42 });

            var result = await _getPendingHandler.Handle(
                new GetPendingFollowUpsByEmployeeQuery(42, 1, 50),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(2));
                Assert.That(result.Items.All(f => f.CompletedAt == null));
            });
        }

        [Test]
        public async Task GetPendingFollowUpsByEmployee_ManagerCanReadDirectReport()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(10);

            var list = new List<FollowUpDto>
            {
                new() { Id = 1, CompletedAt = null },
            };

            _followUpRepo
                .Setup(x => x.GetPendingByAssignedTo(42, 1, 50, null, null, CancellationToken.None))
                .ReturnsAsync(new PagedResult<FollowUpDto>(list, 1, 50, list.Count));
            _employeeRepo
                .Setup(x => x.GetById(42, CancellationToken.None))
                .ReturnsAsync(
                    new Employee()
                    {
                        Id = 42,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 10,
                    }
                );
            _employeeRepo
                .Setup(x => x.IsManagedBy(42, 10, CancellationToken.None))
                .ReturnsAsync(true);

            var result = await _getPendingHandler.Handle(
                new GetPendingFollowUpsByEmployeeQuery(42, 1, 50),
                CancellationToken.None
            );

            Assert.That(result.Items, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task GetPendingFollowUpsByEmployee_ExcludeDueToday_PassesTodayWindowToRepository()
        {
            _followUpRepo
                .Setup(x =>
                    x.GetPendingByAssignedTo(
                        42,
                        1,
                        50,
                        It.IsAny<DateTime?>(),
                        It.IsAny<DateTime?>(),
                        CancellationToken.None
                    )
                )
                .ReturnsAsync(new PagedResult<FollowUpDto>(new List<FollowUpDto>(), 1, 50, 0));
            _employeeRepo
                .Setup(x => x.GetById(42, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 42 });

            await _getPendingHandler.Handle(
                new GetPendingFollowUpsByEmployeeQuery(42, 1, 50, true),
                CancellationToken.None
            );

            _followUpRepo.Verify(
                x =>
                    x.GetPendingByAssignedTo(
                        42,
                        1,
                        50,
                        It.Is<DateTime?>(value => value.HasValue),
                        It.Is<DateTime?>(value => value.HasValue),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public async Task NotReadyFollowUp_Qualified_RequiresNewFollowUp()
        {
            var followUp = new FollowUp
            {
                Id = 1,
                LeadId = 10,
                AssignedTo = 42,
            };

            _followUpRepo.Setup(x => x.GetById(1, CancellationToken.None)).ReturnsAsync(followUp);
            _leadRepo
                .Setup(x => x.UpdateStatus(10, LeadStatus.Qualified, CancellationToken.None))
                .Returns(Task.CompletedTask);
            _leadRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(
                    new Lead()
                    {
                        Id = 10,
                        Status = LeadStatus.Contacted,
                        CreatedAt = DateTime.UtcNow,
                        SalesRepId = 42,
                    }
                );
            _employeeRepo
                .Setup(x => x.GetById(42, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 42,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 10,
                    }
                );

            var commandMissingInfo = new MarkFollowUpCompletedCommand(
                Id: 1,
                CompletedAt: DateTime.UtcNow,
                Result: FollowUpCompletionResult.NotReady
            );

            var ex = Assert.ThrowsAsync<BusinessRuleException>(() =>
                _markCompletedHandler.Handle(commandMissingInfo, CancellationToken.None)
            );
            Assert.That(ex!.Message, Is.EqualTo("Qualified lead requires a new follow-up"));

            // Now providing proper new follow-up info
            var commandWithFollowUp = new MarkFollowUpCompletedCommand(
                Id: 1,
                CompletedAt: DateTime.UtcNow,
                Result: FollowUpCompletionResult.NotReady,
                NewFollowUpDueAt: DateTime.UtcNow.AddDays(7),
                NewFollowUpNotes: "Follow up in 1 week"
            );

            await _markCompletedHandler.Handle(commandWithFollowUp, CancellationToken.None);

            _followUpRepo.Verify(
                x => x.MarkCompleted(1, It.IsAny<DateTime>(), CancellationToken.None),
                Times.Exactly(2)
            );
            _leadRepo.Verify(
                x => x.UpdateStatus(10, LeadStatus.Qualified, CancellationToken.None),
                Times.Once
            );
            _followUpRepo.Verify(
                x =>
                    x.Create(
                        It.Is<FollowUp>(f =>
                            f.LeadId == 10 && f.AssignedTo == 42 && f.Notes == "Follow up in 1 week"
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public async Task NotReadyFollowUp_WhenCompletedByAdmin_AssignsNextFollowUpToExistingAssignee()
        {
            _currentUser.SetupGet(x => x.EmployeeId).Returns(99);
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            var followUp = new FollowUp
            {
                Id = 4,
                LeadId = 10,
                AssignedTo = 42,
            };

            _followUpRepo.Setup(x => x.GetById(4, CancellationToken.None)).ReturnsAsync(followUp);
            _leadRepo
                .Setup(x => x.UpdateStatus(10, LeadStatus.Qualified, CancellationToken.None))
                .Returns(Task.CompletedTask);
            _leadRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(
                    new Lead
                    {
                        Id = 10,
                        Status = LeadStatus.Contacted,
                        CreatedAt = DateTime.UtcNow,
                        SalesRepId = 42,
                    }
                );
            _employeeRepo
                .Setup(x => x.GetById(42, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 42,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 10,
                    }
                );

            await _markCompletedHandler.Handle(
                new MarkFollowUpCompletedCommand(
                    Id: 4,
                    CompletedAt: DateTime.UtcNow,
                    Result: FollowUpCompletionResult.NotReady,
                    NewFollowUpDueAt: DateTime.UtcNow.AddDays(7),
                    NewFollowUpNotes: "Follow up again"
                ),
                CancellationToken.None
            );

            _followUpRepo.Verify(
                x =>
                    x.Create(
                        It.Is<FollowUp>(f =>
                            f.LeadId == 10 && f.AssignedTo == 42 && f.Notes == "Follow up again"
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
            _employeeRepo.Verify(x => x.GetById(99, CancellationToken.None), Times.Never);
        }

        [Test]
        public async Task BoughtFollowUp_UpdatesLeadToWon_NoNewFollowUp()
        {
            var followUp = new FollowUp
            {
                Id = 2,
                LeadId = 11,
                AssignedTo = 42,
            };

            _followUpRepo.Setup(x => x.GetById(2, CancellationToken.None)).ReturnsAsync(followUp);

            _leadRepo
                .Setup(x => x.UpdateStatus(11, LeadStatus.Won, CancellationToken.None))
                .Returns(Task.CompletedTask);

            _leadRepo
                .Setup(x => x.GetById(11, CancellationToken.None))
                .ReturnsAsync(
                    new Lead()
                    {
                        Id = 11,
                        Status = LeadStatus.Qualified,
                        CreatedAt = DateTime.UtcNow,
                        SalesRepId = 42,
                    }
                );
            _employeeRepo
                .Setup(x => x.GetById(42, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 42,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 7,
                    }
                );
            _orderRepo
                .Setup(x => x.Create(It.IsAny<Order>(), CancellationToken.None))
                .ReturnsAsync(77);

            var command = new MarkFollowUpCompletedCommand(
                Id: 2,
                CompletedAt: DateTime.UtcNow,
                Result: FollowUpCompletionResult.Bought
            );

            var result = await _markCompletedHandler.Handle(command, CancellationToken.None);

            _followUpRepo.Verify(
                x => x.MarkCompleted(2, It.IsAny<DateTime>(), CancellationToken.None),
                Times.Once
            );

            _leadRepo.Verify(
                x => x.UpdateStatus(11, LeadStatus.Won, CancellationToken.None),
                Times.Once
            );

            _followUpRepo.Verify(
                x => x.Create(It.IsAny<FollowUp>(), CancellationToken.None),
                Times.Never
            );

            _orderRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Order>(order =>
                            order.LeadId == 11
                            && order.SalesRepId == 42
                            && order.OverseenByManagerId == 7
                            && order.TotalAmount == 0
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
            Assert.Multiple(() =>
            {
                Assert.That(result.FollowUpId, Is.EqualTo(2));
                Assert.That(result.LeadId, Is.EqualTo(11));
                Assert.That(result.Result, Is.EqualTo(FollowUpCompletionResult.Bought));
                Assert.That(result.LeadStatus, Is.EqualTo(LeadStatus.Won));
                Assert.That(result.OrderId, Is.EqualTo(77));
            });
        }

        [Test]
        public async Task DeclinedFollowUp_UpdatesLeadToLost_NoNewFollowUp()
        {
            var followUp = new FollowUp
            {
                Id = 3,
                LeadId = 12,
                AssignedTo = 42,
            };

            _followUpRepo.Setup(x => x.GetById(3, CancellationToken.None)).ReturnsAsync(followUp);

            _leadRepo
                .Setup(x => x.UpdateStatus(12, LeadStatus.Lost, CancellationToken.None))
                .Returns(Task.CompletedTask);

            _leadRepo
                .Setup(x => x.GetById(12, CancellationToken.None))
                .ReturnsAsync(
                    new Lead()
                    {
                        Id = 12,
                        Status = LeadStatus.Qualified,
                        CreatedAt = DateTime.UtcNow,
                    }
                );

            var command = new MarkFollowUpCompletedCommand(
                Id: 3,
                CompletedAt: DateTime.UtcNow,
                Result: FollowUpCompletionResult.Declined
            );

            await _markCompletedHandler.Handle(command, CancellationToken.None);

            _followUpRepo.Verify(
                x => x.MarkCompleted(3, It.IsAny<DateTime>(), CancellationToken.None),
                Times.Once
            );

            _leadRepo.Verify(
                x => x.UpdateStatus(12, LeadStatus.Lost, CancellationToken.None),
                Times.Once
            );

            _followUpRepo.Verify(
                x => x.Create(It.IsAny<FollowUp>(), CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public void MarkCompleted_FollowUpNotFound_Throws()
        {
            _followUpRepo
                .Setup(x => x.GetById(99, CancellationToken.None))
                .ReturnsAsync((FollowUp?)null);

            var command = new MarkFollowUpCompletedCommand(
                Id: 99,
                CompletedAt: DateTime.UtcNow,
                Result: FollowUpCompletionResult.Bought
            );

            Assert.ThrowsAsync<NotFoundException>(() =>
                _markCompletedHandler.Handle(command, CancellationToken.None)
            );
        }

        // Update tests
        [Test]
        public async Task PostponeFollowUp_UpdatesDueAtAndNotes()
        {
            var followUp = new FollowUp
            {
                Id = 1,
                AssignedTo = 42,
                Notes = "Initial note",
                DueAt = DateTime.UtcNow,
            };
            _followUpRepo.Setup(x => x.GetById(1, CancellationToken.None)).ReturnsAsync(followUp);

            var newDue = DateTime.UtcNow.AddDays(3);
            var newNotes = "Postponed due to client request";

            var command = new UpdateFollowUpCommand(Id: 1, DueAt: newDue, Notes: newNotes);

            await _updateHandler.Handle(command, CancellationToken.None);

            _followUpRepo.Verify(
                x =>
                    x.Update(
                        It.Is<FollowUp>(f =>
                            f.Id == 1
                            && f.DueAt == newDue
                            && f.Notes == "Initial note" + "\n" + newNotes
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public void PostponeFollowUp_NotAssigned_ThrowsForbidden()
        {
            var followUp = new FollowUp
            {
                Id = 1,
                AssignedTo = 99,
                Notes = "Note",
            };
            _followUpRepo.Setup(x => x.GetById(1, CancellationToken.None)).ReturnsAsync(followUp);

            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);

            var command = new UpdateFollowUpCommand(
                Id: 1,
                DueAt: DateTime.UtcNow.AddDays(1),
                Notes: "Trying to postpone"
            );

            var ex = Assert.ThrowsAsync<ForbiddenException>(() =>
                _updateHandler.Handle(command, CancellationToken.None)
            );
            Assert.That(ex!.Message, Is.EqualTo("You do not have access to this follow-up."));
        }

        [Test]
        public void FollowUpNotFound_Throws()
        {
            _followUpRepo
                .Setup(x => x.GetById(99, CancellationToken.None))
                .ReturnsAsync((FollowUp?)null);

            var command = new UpdateFollowUpCommand(
                Id: 99,
                DueAt: DateTime.UtcNow.AddDays(1),
                Notes: "Some notes"
            );

            Assert.ThrowsAsync<NotFoundException>(() =>
                _updateHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public async Task AdminCanUpdateAnyFollowUp()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            var followUp = new FollowUp
            {
                Id = 1,
                AssignedTo = 99,
                Notes = "Note",
                DueAt = DateTime.UtcNow,
            };
            _followUpRepo.Setup(x => x.GetById(1, CancellationToken.None)).ReturnsAsync(followUp);

            var command = new UpdateFollowUpCommand(
                Id: 1,
                DueAt: DateTime.UtcNow.AddDays(5),
                Notes: "Updated by admin"
            );

            await _updateHandler.Handle(command, CancellationToken.None);

            _followUpRepo.Verify(
                x => x.Update(It.IsAny<FollowUp>(), CancellationToken.None),
                Times.Once
            );
        }

        [Test]
        public async Task GetFollowUpsDueToday_ReturnsTodayFollowUps()
        {
            var timestamp = new DateTime(2026, 3, 19, 14, 59, 33);

            var followUps = new List<FollowUpDto>
            {
                new()
                {
                    Id = 1,
                    ContactName = "Alice",
                    Email = "alice@test.com",
                    Phone = "123456",
                    CompanyName = "Acme Inc",
                    DueAt = timestamp.AddHours(2), // not overdue
                    Notes = "Call at 10am",
                },
                new()
                {
                    Id = 2,
                    ContactName = "Bob",
                    Email = "bob@test.com",
                    Phone = null,
                    CompanyName = "Beta LLC",
                    DueAt = timestamp.AddHours(-2), // overdue
                    Notes = "Follow up in afternoon",
                },
            };

            _followUpRepo
                .Setup(x =>
                    x.GetDueBetweenForEmployee(
                        It.IsAny<long>(),
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        1,
                        50,
                        CancellationToken.None
                    )
                )
                .ReturnsAsync(new PagedResult<FollowUpDto>(followUps, 1, 50, followUps.Count));

            var handler = new GetFollowUpsDueTodayHandler(
                new Mock<ILogger<GetFollowUpsDueTodayHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );

            var result = await handler.Handle(
                new GetFollowUpsDueTodayQuery(timestamp, 1, 50, _currentUser.Object.EmployeeId),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(2));
                Assert.That(result.Items.Any(f => f.ContactName == "Alice"));
                Assert.That(result.Items.Any(f => f.ContactName == "Bob"));
                Assert.That(result.Items[0].IsOverdue, Is.False);
                Assert.That(result.Items[1].IsOverdue, Is.True);
            });
        }

        [Test]
        public async Task GetFollowUpsDueToday_UsesRequestedTimeZoneDayWindow()
        {
            var timestamp = new DateTime(2026, 5, 15, 12, 0, 0, DateTimeKind.Utc);

            _followUpRepo
                .Setup(x =>
                    x.GetDueBetweenForEmployee(
                        42,
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        1,
                        50,
                        CancellationToken.None
                    )
                )
                .ReturnsAsync(new PagedResult<FollowUpDto>(new List<FollowUpDto>(), 1, 50, 0));

            var handler = new GetFollowUpsDueTodayHandler(
                new Mock<ILogger<GetFollowUpsDueTodayHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );

            await handler.Handle(
                new GetFollowUpsDueTodayQuery(timestamp, 1, 50, 42, "Europe/Skopje"),
                CancellationToken.None
            );

            _followUpRepo.Verify(
                x =>
                    x.GetDueBetweenForEmployee(
                        42,
                        new DateTime(2026, 5, 14, 22, 0, 0, DateTimeKind.Utc),
                        new DateTime(2026, 5, 15, 22, 0, 0, DateTimeKind.Utc),
                        1,
                        50,
                        CancellationToken.None
                    ),
                Times.Once
            );
        }
    }
}
