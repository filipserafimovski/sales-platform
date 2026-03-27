using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Authorization;

namespace SalesPlatform.Application.NoCallList
{
    public static class NoCallListGuards
    {
        public static void EnsureCanRemove(ICurrentUser user)
        {
            AuthorizationGuard.RequireAdmin(user);
        }

        public static async Task EnsureNotBlocked(
            long? contactId,
            long? companyId,
            Func<long, CancellationToken, Task<bool>>? isContactBlocked = null,
            Func<long, CancellationToken, Task<bool>>? isCompanyBlocked = null,
            CancellationToken cancellationToken = default
        )
        {
            if (contactId.HasValue && isContactBlocked is not null)
            {
                if (await isContactBlocked(contactId.Value, cancellationToken))
                {
                    throw new InvalidOperationException("Contact is on no-call list");
                }
            }

            if (companyId.HasValue && isCompanyBlocked is not null)
            {
                if (await isCompanyBlocked(companyId.Value, cancellationToken))
                {
                    throw new InvalidOperationException("Company is on no-call list");
                }
            }
        }
    }
}
