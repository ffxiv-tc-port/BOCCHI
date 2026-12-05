using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BOCCHI.Data;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;

namespace BOCCHI.Modules.Treasure;

/// <summary>讀目前區域版面裡的寶箱生成點（模型是青銅或白銀寶箱的 Treasure 列）。只在框架執行緒呼叫，指標不留到呼叫結束之後。</summary>
public static class TreasureLayout
{
    public const uint BronzeModel = 1596;

    public const uint SilverModel = 1597;

    /// <returns>false＝版面還沒就緒（區域切換、讀圖中），<paramref name="why"/> 是給記錄的原因，<paramref name="into"/> 不動。</returns>
    public static unsafe bool TryRead(List<TreasureData.TreasureDatum> into, out string why)
    {
        // LayoutWorld 是 isPointer 的靜態位址，Instance() 回的是槽裡的值，區域切換期間可以是 null。
        var layoutWorld = LayoutWorld.Instance();
        if (layoutWorld == null)
        {
            why = "讀不到 LayoutWorld（區域切換中？）";
            return false;
        }

        var layout = layoutWorld->ActiveLayout;
        if (layout == null)
        {
            why = "沒有使用中的版面（讀圖中？）";
            return false;
        }

        if (!layout->InstancesByType.TryGetValue(InstanceType.Treasure, out var mapPtr, false))
        {
            why = "版面裡沒有寶箱類的實例（改版後 InstanceType 可能變了）";
            return false;
        }

        var sheet = Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Treasure>();
        foreach (ILayoutInstance* instance in mapPtr.Value->Values)
        {
            var transform = instance->GetTransformImpl();
            var position = transform->Translation;
            if (position.Y <= -10f)
            {
                continue;
            }

            // ClientStructs 沒有寶箱實例的結構，只能讀原始位移；改版日要重驗（位移錯了由 MatchesBuiltInData 擋下）。
            var treasureRowId = Unsafe.Read<uint>((byte*)instance + 0x30);
            if (sheet.GetRowOrDefault(treasureRowId) is not { } row)
            {
                continue;
            }

            var sgbId = row.SGB.RowId;
            if (sgbId != BronzeModel && sgbId != SilverModel)
            {
                continue;
            }

            into.Add(new TreasureData.TreasureDatum(treasureRowId, position, sgbId));
        }

        why = string.Empty;
        return true;
    }

    /// <summary>
    /// 讀到的生成點能不能拿來規劃：至少一筆、而且至少一筆的列號在內建資料（<see cref="TreasureData.Levels"/>）裡。
    /// 列號在改版後重編或 0x30 位移變了就會對不上：規劃的起點不在成本表上，只能停下並說原因。
    /// </summary>
    public static bool MatchesBuiltInData(IReadOnlyCollection<TreasureData.TreasureDatum> read, out string why)
    {
        if (read.Count == 0)
        {
            why = "版面裡讀不到青銅或白銀寶箱的生成點（0 筆）";
            return false;
        }

        var known = 0;
        foreach (var datum in read)
        {
            if (TreasureData.Levels.ContainsKey(datum.Id))
            {
                known++;
            }
        }

        if (known == 0)
        {
            why = $"版面讀到 {read.Count} 個寶箱生成點，但沒有一個在內建資料裡（多半是改版後列號重編）";
            return false;
        }

        why = string.Empty;
        return true;
    }
}
