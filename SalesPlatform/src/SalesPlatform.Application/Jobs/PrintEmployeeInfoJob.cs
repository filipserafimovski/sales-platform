using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Queries;

namespace SalesPlatform.Application.Jobs;

// ToDo: Remove once legit background jobs are implemented, this serves as an example
public class PrintEmployeeInfoJob(IDispatcher dispatcher) : IBackgroundJob
{
    public Task ExecuteAsync() => throw new NotSupportedException();

    public async Task ExecuteAsync(long employeeId)
    {
        var employee = await dispatcher.Send(new GetEmployeeByIdQuery(employeeId));
        Console.WriteLine(@"Printing employee details..........");
        Console.WriteLine($"Name: {employee.Name}");
        Console.WriteLine($"Email: {employee.Email}");
        Console.WriteLine($"Role: {employee.Role.ToString()}");
    }
}
