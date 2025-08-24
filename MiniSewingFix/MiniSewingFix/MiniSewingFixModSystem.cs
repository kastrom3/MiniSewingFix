using Vintagestory.API.Common;
using Vintagestory.GameContent;
using HarmonyLib;

namespace MiniSewingFix
{
    public class MiniSewingFixMod : ModSystem
    {
        public static MiniSewingFixMod Instance { get; private set; }
        public ICoreAPI Api { get; private set; }

        private Harmony _harmony;

        public override void Start(ICoreAPI api)
        {
            base.Start(api);
            Instance = this;
            Api = api;

            // Устанавливаем API для патча
            ItemWearable_TryMergeStacks_Patch.Api = api;

            _harmony = new Harmony("com.yourname.minisewingfix");
            _harmony.PatchAll();
            api.Logger.Notification("MiniSewingFix loaded - Repair limits applied");
        }

        public override void Dispose()
        {
            _harmony?.UnpatchAll();
            Instance = null;
            Api = null;
            base.Dispose();
        }
    }
}