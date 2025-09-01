using Vintagestory.API.Common;
using Vintagestory.GameContent;
using HarmonyLib;
using Vintagestory.API.Server;
using Vintagestory.API.Client;

namespace MiniSewingFix
{
    public class MiniSewingFixMod : ModSystem
    {

        ICoreAPI api;
        ICoreClientAPI capi;
        ICoreServerAPI sapi;

        public const string patchName = "com.kastrom3.minisewingfix";

        Harmony harmony;

        public override void Start(ICoreAPI api)
        {
            base.Start(api);

            this.api = api;

            // Устанавливаем API для патча
            ItemWearable_TryMergeStacks_Patch.Api = api;

            harmony = new(patchName);
            harmony.PatchAll();
        }

        public override void StartServerSide(ICoreServerAPI api)
        {
            base.StartServerSide(api);

            sapi = api;
        }

        public override void StartClientSide(ICoreClientAPI api)
        {
            base.StartClientSide(api);

            capi = api;
        }

        public override void Dispose()
        {
            base.Dispose();
            harmony.UnpatchAll(patchName);
        }
    }
}