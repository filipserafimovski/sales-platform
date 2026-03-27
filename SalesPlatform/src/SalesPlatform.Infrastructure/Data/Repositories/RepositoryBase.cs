using System.Data.Common;
using SalesPlatform.Application.Abstractions.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public abstract class RepositoryBase(IUnitOfWork unitOfWork)
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    protected DbCommand CreateCommand(string sql)
    {
        var cmd = _unitOfWork.Connection.CreateCommand();
        cmd.CommandText = sql;

        if (_unitOfWork.Transaction is not null)
        {
            cmd.Transaction = _unitOfWork.Transaction;
        }
        return cmd;
    }
}
