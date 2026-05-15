using System.Data.Common;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public abstract class RepositoryBase(UnitOfWork unitOfWork)
{
    protected async Task<DbCommand> CreateCommand(
        string sql,
        CancellationToken cancellationToken = default
    )
    {
        var connection = await unitOfWork.GetOpenConnectionAsync(cancellationToken);
        var cmd = connection.CreateCommand();
        cmd.CommandText = sql;

        if (unitOfWork.Transaction is not null)
        {
            cmd.Transaction = unitOfWork.Transaction;
        }
        return cmd;
    }
}
