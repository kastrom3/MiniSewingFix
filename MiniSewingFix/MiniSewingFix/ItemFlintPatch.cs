using HarmonyLib;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace MiniSewingFix
{
    [HarmonyPatch(typeof(ItemFlint))]
    [HarmonyPatch("OnHeldInteractStart")]
    public class ItemFlintPatch
    {
        public static bool Prefix(ItemFlint __instance, ItemSlot slot, EntityAgent byEntity, 
            BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handling)
        {
            // Проверяем Shift + Ctrl
            if (byEntity.Controls.ShiftKey && byEntity.Controls.CtrlKey && blockSel != null)
            {
                IWorldAccessor world = byEntity.World;
                
                // Получаем поведение GroundStorable (правильное имя)
                CollectibleBehavior groundStorable = __instance.CollectibleBehaviors?
                    .FirstOrDefault(b => b is CollectibleBehaviorGroundStorable);
                
                if (groundStorable != null)
                {
                    // Вызываем стандартное поведение размещения на земле с правильными параметрами
                    EnumHandling enumHandling = EnumHandling.PassThrough;
                    groundStorable.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handling, ref enumHandling);
                    
                    if (enumHandling == EnumHandling.PreventSubsequent || handling == EnumHandHandling.PreventDefault)
                    {
                        return false; // Прерываем оригинальный метод
                    }
                }
            }
            
            return true; // Продолжаем оригинальный метод
        }
    }
}