using Dalamud.Game.ClientState.Conditions;
using ECommons.DalamudServices;

namespace BOCCHI.Automation;

public static class SelfActionConditions
{
    /// <summary>
    /// 角色正在戰鬥、倒地、詠唱、跳躍、被占用、對話／過場或讀圖中：這時不自己開始修理、換職業這類動作。
    /// <paramref name="mounted"/>＝騎乘中也算（緊接在戰鬥之後判）。只在框架執行緒呼叫。
    /// </summary>
    public static bool Blocks(bool mounted)
    {
        var condition = Svc.Condition;
        return condition[ConditionFlag.InCombat]
               || (mounted && condition[ConditionFlag.Mounted])
               || condition[ConditionFlag.Unconscious]
               || condition[ConditionFlag.Casting]
               || condition[ConditionFlag.Casting87]
               || condition[ConditionFlag.Jumping]
               || condition[ConditionFlag.Jumping61]
               || condition[ConditionFlag.Occupied]
               || condition[ConditionFlag.Occupied30]
               || condition[ConditionFlag.Occupied33]
               || condition[ConditionFlag.Occupied38]
               || condition[ConditionFlag.Occupied39]
               || condition[ConditionFlag.OccupiedInEvent]
               || condition[ConditionFlag.OccupiedInQuestEvent]
               || condition[ConditionFlag.OccupiedInCutSceneEvent]
               || condition[ConditionFlag.BetweenAreas]
               || condition[ConditionFlag.BetweenAreas51];
    }
}
