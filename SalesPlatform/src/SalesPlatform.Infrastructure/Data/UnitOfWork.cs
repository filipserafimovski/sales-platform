using System.Data.Common;
using SalesPlatform.Application.Abstractions.Repositories;

namespace SalesPlatform.Infrastructure.Data
{
    public sealed class UnitOfWork(IDbConnectionFactory factory) : IUnitOfWork
    {
        private readonly SemaphoreSlim _connectionLock = new(1, 1);

        public DbConnection Connection =>
            _connection
            ?? throw new InvalidOperationException(
                "The database connection has not been opened yet."
            );

        private DbConnection? _connection;
        public DbTransaction? Transaction { get; private set; }

        public static async Task<UnitOfWork> CreateAsync(IDbConnectionFactory factory)
        {
            var unitOfWork = new UnitOfWork(factory);
            await unitOfWork.GetOpenConnectionAsync();
            return unitOfWork;
        }

        public async Task<DbConnection> GetOpenConnectionAsync(
            CancellationToken cancellationToken = default
        )
        {
            if (_connection is not null)
            {
                return _connection;
            }

            await _connectionLock.WaitAsync(cancellationToken);
            try
            {
                _connection ??= await factory.OpenConnectionAsync();
                return _connection;
            }
            finally
            {
                _connectionLock.Release();
            }
        }

        public async Task BeginTransactionAsync(CancellationToken cancellationToken)
        {
            var connection = await GetOpenConnectionAsync(cancellationToken);
            Transaction = await connection.BeginTransactionAsync(cancellationToken);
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
            _connectionLock.Dispose();

            if (Transaction is not null)
            {
                await Transaction.DisposeAsync();
            }

            if (_connection is not null)
            {
                await _connection.DisposeAsync();
            }
        }
    }
}
