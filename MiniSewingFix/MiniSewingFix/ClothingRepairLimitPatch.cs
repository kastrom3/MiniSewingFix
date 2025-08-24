using HarmonyLib;
using System;
using System.Numerics;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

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
                        // 4. Если в рамках лимита, проверяем 10% шанс поломки
                        if (random.NextDouble() < 0.1 && currentCondition > 0f)
                        {
                            // ЛОГИКА ПОЛОМКИ
                            float damage = (float)(random.NextDouble() * 0.2 + 0.1) * currentCondition;
                            float newCondition = Math.Max(0f, currentCondition - damage);
                            __instance.ChangeCondition(op.SinkSlot, newCondition - currentCondition);

                            op.SourceSlot.TakeOut(1); // Используем ресурс

                            player.Entity.World.PlaySoundAt(new AssetLocation("sounds/effect/clothrip"), player.Entity, null, randomizePitch: true, 16f, 0.5f); //Воспроизводим звук поломки

                            return false; // Полностью отменяем стандартный ремонт
                        }
                        // 5.  Если поломка не произошла, чиним до лимита
                        if (currentCondition + repairStrength > 0.6f)
                        {
                            // ЛОГИКА ОГРАНИЧЕННОГО РЕМОНТА
                            float effectiveRepair = 0.6f - currentCondition;
                            __instance.ChangeCondition(op.SinkSlot, effectiveRepair);

                            op.SourceSlot.TakeOut(1); // Используем ресурс

                            player.Entity.World.PlaySoundAt(new AssetLocation("sounds/player/clothrepair"), player.Entity, null, randomizePitch: true, 16f, 0.5f); //Воспроизводим звук починки

                            return false; // Отменяем стандартный ремонт, т.к. мы его уже сделали
                        }
                    }
                }
            }
            // 6. Если у игрока есть черта или ремонт в пределах нормы, позволяем игре сделать всё самой
            player.Entity.World.PlaySoundAt(new AssetLocation("sounds/player/clothrepair"), player.Entity, null, randomizePitch: true, 16f, 0.5f); //Воспроизводим звук починки
            return true;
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
    }
}