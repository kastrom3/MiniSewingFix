using HarmonyLib;
using System;
using System.Numerics;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.GameContent;
using static MiniSewingFix.Lib.ItemChecks;

namespace MiniSewingFix
{
    [HarmonyPatch(typeof(ItemWearable))]
    [HarmonyPatch("TryMergeStacks")]
    public class ItemWearable_TryMergeStacks_Patch
    {
        // Статическое поле для хранения API
        public static ICoreAPI Api;

        // Генератор случайных чисел
        private static readonly Random random = new Random();

        static bool Prefix(ItemStackMergeOperation op, ItemWearable __instance)
        {
            IPlayer player = op.ActingPlayer;

            if (HasKit(player))
            {
                if (player == null) return true;

                float currentCondition = op.SinkSlot.Itemstack.Attributes.GetFloat("condition");
                bool hasClothierTrait = CheckClothierTrait(player, Api);

                // 1. Проверяем, это попытка ремонта?
                if (op.CurrentPriority == EnumMergePriority.DirectMerge)
                {
                    float repairStrength = op.SourceSlot.Itemstack?.ItemAttributes?["clothingRepairStrength"].AsFloat() ?? 0f;
                    bool isRepairAttempt = (repairStrength > 0f && !op.SinkSlot.Empty && currentCondition < 1f);

                    if (isRepairAttempt)
                    {
                        // 2. Если у игрока нет черты Портного, обрабатываем по-своему
                        if (!hasClothierTrait)
                        {
                            // 3. Проверяем лимит в 60%
                            if (currentCondition >= 0.6f)
                            {
                                return false; // Отменяем стандартный ремонт
                            }

                            // 4. ЗАРАНЕЕ определяем, будет ли поломка
                            bool willBreakdown = (currentCondition > 0f && random.NextDouble() < 0.1f);

                            if (willBreakdown)
                            {
                                // ЛОГИКА ПОЛОМКИ
                                float damage = (float)(random.NextDouble() * 0.2 + 0.1) * currentCondition;
                                float newCondition = Math.Max(0f, currentCondition - damage);
                                __instance.ChangeCondition(op.SinkSlot, newCondition - currentCondition);

                                op.SourceSlot.TakeOut(1); // Используем ресурс
                                DamageSewingKit(player, repairStrength); // Тратим прочность sewing kit

                                player.Entity.World.PlaySoundAt(new AssetLocation("sounds/effect/clothrip"), player.Entity, null, randomizePitch: true, 16f, 0.5f);

                                return false; // Полностью отменяем стандартный ремонт
                            }
                            else
                            {
                                // ЛОГИКА ОГРАНИЧЕННОГО РЕМОНТА
                                float effectiveRepair = Math.Min(repairStrength, 0.6f - currentCondition);
                                __instance.ChangeCondition(op.SinkSlot, effectiveRepair);

                                op.SourceSlot.TakeOut(1); // Используем ресурс
                                DamageSewingKit(player, repairStrength); // Тратим прочность sewing kit

                                player.Entity.World.PlaySoundAt(new AssetLocation("sounds/player/clothrepair"), player.Entity, null, randomizePitch: true, 16f, 0.5f);

                                return false; // Отменяем стандартный ремонт
                            }
                        }
                        else
                        {
                            // 6. Если у игрока есть черта Портного, позволяем стандартный ремонт
                            DamageSewingKit(player, repairStrength);
                            player.Entity.World.PlaySoundAt(new AssetLocation("sounds/player/clothrepair"), player.Entity, null, randomizePitch: true, 16f, 0.5f);
                            return true;
                        }
                    }
                }
                return false;
            }
            return false;
        }

        // Проверка наличия черты через систему персонажей
        private static bool CheckClothierTrait(IPlayer player, ICoreAPI api)
        {
            if (player == null || api == null) return false;

            try
            {
                var characterSystem = api.ModLoader.GetModSystem<CharacterSystem>();
                if (characterSystem != null)
                {
                    return characterSystem.HasTrait(player, "clothier");
                }
            }
            catch (Exception ex)
            {
                api.Logger.Warning($"Failed to check clothier trait: {ex.Message}");
            }

            return false;
        }

        // Метод для траты прочности sewing kit
        private static void DamageSewingKit(IPlayer player, float repairStrength)
        {
            if (player == null) return;

            // Ищем sewing kit во всём инвентаре
            foreach (ItemSlot slot in player.InventoryManager.GetHotbarInventory())
                if (slot.Itemstack != null)
                    if (slot.Itemstack.Item != null)
                        if (slot.Itemstack.Item.Code.FirstCodePart() == kitCode && slot.Itemstack.Item.Code.Domain == modDomain)
                        {
                            if (repairStrength > 0.4) // Если починка восстанавливает больше 40%
                            {
                                slot.Itemstack.Item.DamageItem(player.Entity.World, player.Entity, slot, 3); // Наносим урон sewingkit (3 единицы прочности)
                            }
                            else if(repairStrength > 0.15) // Если починка восстанавливает больше 15%
                            {
                                slot.Itemstack.Item.DamageItem(player.Entity.World, player.Entity, slot, 2); // Наносим урон sewingkit (2 единицы прочности)
                            }
                            else
                            {
                                slot.Itemstack.Item.DamageItem(player.Entity.World, player.Entity, slot, 1); // Наносим урон sewingkit (1 единицу прочности)
                            }

                            // Если предмет сломался, удаляем его
                            if (slot.Itemstack?.Item == null || slot.Itemstack.StackSize == 0)
                        {
                            slot.Itemstack = null;
                        }

                        return; // Тратим прочность только одного sewing kit
            }
        }
    }
}