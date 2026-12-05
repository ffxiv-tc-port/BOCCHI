using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using ECommons.Automation.NeoTaskManager;
using ECommons.DalamudServices;
using Ocelot;
using Ocelot.IPC;

namespace BOCCHI.Chains;

/// <summary>
/// 「走到魔路旁」那一步的等待：到了就往下；超過 <see cref="LimitMs"/> 還沒到也照原流程往下（寫一行 Information、聊天視窗提示一次），
/// 之後的傳送步驟本來就有自己的距離判斷。每條動作鏈建一個（建鏈時 new），不跨嘗試共用；只在框架執行緒用。
/// </summary>
public sealed class AethernetArrivalWait(string what)
{
    public const int LimitMs = 30_000;

    // 0＝這一步還沒開始等。
    private long startedAt;

    public bool TimedOut { get; private set; }

    /// <summary>每拍呼叫；回 true＝往下走（到了，或等滿 <see cref="LimitMs"/>）。</summary>
    public bool Step(bool arrived, long now)
    {
        if (arrived)
        {
            return true;
        }

        if (startedAt == 0)
        {
            startedAt = now;
            return false;
        }

        if (now - startedAt < LimitMs)
        {
            return false;
        }

        TimedOut = true;
        return true;
    }

    /// <param name="describe">逾時那一行要附的現況（離中心多遠、Lifestream 認得的魔路）；只在逾時呼叫一次。</param>
    public TaskManagerTask Task(Func<bool> arrived, Func<string> describe)
    {
        // 外層時限只是保險：Step 在 LimitMs 就會回 true；不中止整條鏈，照原流程往下。
        return new TaskManagerTask(() =>
        {
            if (!Step(arrived(), Environment.TickCount64))
            {
                return false;
            }

            if (TimedOut)
            {
                Svc.Log.Information($"[BOCCHI][魔路] {what}：等了 {LimitMs / 1000} 秒還沒走到（{describe()}），不再等，照原流程往下");
                Svc.Chat.Print(I18N.T("automation.messages.aethernet_wait_timeout", new Dictionary<string, string> { ["seconds"] = (LimitMs / 1000).ToString() }));
            }

            return true;
        }, "AethernetArrivalWait", new TaskManagerConfiguration { TimeLimitMS = LimitMs + 5_000, AbortOnTimeout = false });
    }

    /// <summary>逾時那一行的現況：離魔路中心多遠、Lifestream 認得的魔路（讀不到也不擲）。</summary>
    public static string Describe(Lifestream lifestream, Vector3 center)
    {
        string active;
        try
        {
            active = lifestream.GetActiveCustomAetheryte().ToString(CultureInfo.InvariantCulture);
        }
        catch (Exception ex)
        {
            active = $"讀不到（{ex.GetType().Name}）";
        }

        var player = Svc.Objects.LocalPlayer;
        var distance = player == null ? "?" : Vector3.Distance(player.Position, center).ToString("F1", CultureInfo.InvariantCulture);
        return $"離魔路中心 {distance} 米、Lifestream 認得的魔路 {active}";
    }
}
