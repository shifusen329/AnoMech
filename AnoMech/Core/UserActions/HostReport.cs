using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using RuleSim.Actions;

namespace AnoMech.Core.UserActions;

// A peer runs no scenario logic: the host decides who lives, from the statuses on its own copy
// of each character. Only what the host acts on (mitigation, regens and healing modifiers) and
// Sprint, which every other client shows, are sent.
internal static class HostReport
{
    public static bool IsReported(ushort statusId)
        => Mitigation.ByStatusId.ContainsKey(statusId) || Healing.Affects(statusId) || statusId == SprintHandler.SprintStatusId;

    public static void RoleStatus(IReadOnlyList<PartyRole> roles, ushort statusId, float duration, int stacks)
    {
        if (IsReported(statusId))
            Plugin.Multiplayer?.ReportAppliedRoleStatus(roles, statusId, duration, (ushort)stacks);
    }
}
