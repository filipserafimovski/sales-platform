using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Commands;
using SalesPlatform.Application.Contact.Handlers;
using SalesPlatform.Application.Contact.Queries;

namespace SalesPlatform.Application.Contact;

public static class ContactServiceCollectionExtensions
{
    public static IServiceCollection AddContactHandlers(this IServiceCollection services)
    {
        services.AddScoped<
            ICommandHandler<CreateContactCommand, long>,
            CreateContactHandler
        >();
        
        services.AddScoped<
            ICommandHandler<UpdateContactCommand>,
            UpdateContactHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetContactByIdQuery, Domain.Entities.Contact?>,
            GetContactByIdHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetContactsByCompanyIdQuery, IReadOnlyList<Domain.Entities.Contact>>,
            GetContactsByCompanyIdHandler
        >();
        
        services.AddScoped<
            ICommandHandler<DeleteContactCommand>,
            DeleteContactHandler
        >();

        return services;
    }
}