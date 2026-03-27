using System.Data.Common;
using SalesPlatform.Application.Abstractions.Repositories;

namespace SalesPlatform.Infrastructure.Data
{
    public sealed class UnitOfWork : IUnitOfWork
    {
        private readonly IDbConnectionFactory _factory;

        public DbConnection Connection { get; private set; } = null!;
        public DbTransaction? Transaction { get; private set; }

        private UnitOfWork(IDbConnectionFactory factory)
        {
            _factory = factory;
        }

        public static async Task<UnitOfWork> CreateAsync(IDbConnectionFactory factory)
        {
            var unitOfWork = new UnitOfWork(factory);
            unitOfWork.Connection = await unitOfWork._factory.OpenConnectionAsync();
            return unitOfWork;
        }

        public async Task BeginTransactionAsync(CancellationToken cancellationToken)
        {
            Transaction = await Connection.BeginTransactionAsync(cancellationToken);
        }

        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            if (Transaction is null)
            {
                throw new InvalidOperationException("No active transaction.");
            }

            await Transaction.CommitAsync(cancellationToken);
            await Transaction.DisposeAsync();
            Transaction = null;
        }

        public async Task RollbackAsync()
        {
            if (Transaction is null)
            {
                return;
            }

            await Transaction.RollbackAsync();
            await Transaction.DisposeAsync();
            Transaction = null;
        }

        public async ValueTask DisposeAsync()
        {
            if (Transaction is not null)
            {
                await Transaction.DisposeAsync();
            }

            await Connection.DisposeAsync();
        }
    }
}
