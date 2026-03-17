using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Leads.Rules
{
    public static class LeadTransitionMap
    {
        private static readonly Dictionary<LeadStatus, LeadStatus[]> ValidTransitions = new()
        {
            [LeadStatus.Contacted] = [LeadStatus.Qualified, LeadStatus.Lost],
            [LeadStatus.Qualified] = [LeadStatus.Won, LeadStatus.Lost],
            [LeadStatus.Lost] = [],
            [LeadStatus.Won] = [],
        };

        public static bool CanTransition(LeadStatus from, LeadStatus to) =>
            ValidTransitions.TryGetValue(from, out var allowed) && allowed.Contains(to);
    }
}
