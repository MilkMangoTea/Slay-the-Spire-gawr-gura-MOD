using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib;
using STS2RitsuLib.Interop;

namespace Gura;

[ModInitializer(nameof(Init))]
public static class Entry
{
    public static void Init()
    {
        GuraSounds.Register();
        var assembly = typeof(Entry).Assembly;
        RitsuLibFramework.EnsureGodotScriptsRegistered(assembly);
        new HarmonyLib.Harmony("MilkMangoTea.Gura").PatchAll(assembly);
        ModTypeDiscoveryHub.RegisterModAssembly("Gura", assembly);
        Log.Info("[Gura] Combat hooks installed and content queued for registration.");
    }
}
