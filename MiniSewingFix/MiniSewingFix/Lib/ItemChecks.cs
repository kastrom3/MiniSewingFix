using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace MiniSewingFix.Lib
{
    public static class ItemChecks
    {
        public const string kitCode = "sewingkit";
        public const string modDomain = "minisewingfix";
        public const string gameDomain = "game";
        
        public static bool GenericItemCheck(IPlayer player, string itemCode, string domain)
        {
            foreach (ItemSlot slot in player.InventoryManager.GetHotbarInventory())
                if (slot.Itemstack != null)
                    if (slot.Itemstack.Item != null)
                        if (slot.Itemstack.Item.Code.FirstCodePart() == itemCode && slot.Itemstack.Item.Code.Domain == domain)
                            return true;
            return false;
        }

        public static bool HasKit(IPlayer player)
        {
            return GenericItemCheck(player, kitCode, modDomain);
        }
    }
}