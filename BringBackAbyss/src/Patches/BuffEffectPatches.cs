using BringBackAbyss.Systems;
using HarmonyLib;
using UnityEngine;

namespace BringBackAbyss.Patches;

[HarmonyPatch(typeof(Glove), "UpdateCDTimer")]
public static class GloveUpdateCDPatch
{
    private static void Prefix(Glove __instance)
    {
        if (!AbyssManager.Instance.IsInOldAbyss || __instance == null) return;
        float speed = AbyssManager.Instance.gloveSpeed;
        if (speed > 0f)
        {
            __instance.CD += Time.deltaTime * speed;
        }
    }
}

[HarmonyPatch(typeof(Hammer), "UpdateCDTimer")]
public static class HammerUpdateCDPatch
{
    private static void Prefix(Hammer __instance)
    {
        if (!AbyssManager.Instance.IsInOldAbyss || __instance == null) return;
        float speed = AbyssManager.Instance.hammerSpeed;
        if (speed > 0f)
        {
            __instance.CD += Time.deltaTime * speed;
        }
    }
}

[HarmonyPatch(typeof(CardUI), "Update")]
public static class CardUIUpdatePatch
{
    private static void Prefix(CardUI __instance)
    {
        if (!AbyssManager.Instance.IsInOldAbyss || __instance == null) return;
        float speed = AbyssManager.Instance.cardSpeed;
        if (speed > 0f && !__instance.isPickUp && __instance.CD < __instance.fullCD)
        {
            __instance.CD = Mathf.Min(__instance.fullCD, __instance.CD + Time.deltaTime * speed);
        }
    }
}

[HarmonyPatch(typeof(CardUI), "Start")]
public static class CardUIStartPatch
{
    private static void Postfix(CardUI __instance)
    {
        if (!AbyssManager.Instance.IsInOldAbyss || __instance == null) return;
        int discount = AbyssManager.Instance.cardLessCost;
        if (discount <= 0 || __instance.theSeedCost <= 0) return;

        __instance.theSeedCost = Mathf.Max(0, __instance.theSeedCost - discount);
        string costStr = __instance.theSeedCost.ToString();
        if (__instance.text != null) __instance.text.text = costStr;
    }
}

[HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool))]
public static class ZombieTakeDamageCritPatch
{
    private static void Prefix(ref int theDamage, IDamageMaker damageFrom)
    {
        if (!AbyssManager.Instance.IsInOldAbyss || theDamage <= 0) return;
        float rate = AbyssManager.Instance.strikeRate;
        float bonus = AbyssManager.Instance.strikeDmg;
        if (rate > 0f && bonus > 0f && UnityEngine.Random.value < rate)
        {
            theDamage = Mathf.RoundToInt(theDamage * (1f + bonus));
        }

        float steal = AbyssManager.Instance.stealHealth;
        if (steal > 0f && damageFrom != null)
        {
            var obj = damageFrom.TryCast<Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase>();
            var plant = obj?.TryCast<Plant>();
            if (plant != null && plant.thePlantHealth < plant.thePlantMaxHealth)
            {
                int heal = Mathf.Max(1, Mathf.RoundToInt(theDamage * steal));
                plant.Recover(heal);
            }
        }
    }
}

[HarmonyPatch(typeof(Plant), nameof(Plant.TakeDamage), typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool))]
public static class PlantTakeDamageBerserkPatch
{
    private static void Prefix(Plant __instance, ref int damage)
    {
        if (!AbyssManager.Instance.IsInOldAbyss || __instance == null || damage <= 0) return;
        float def = AbyssManager.Instance.defence_loseHealth;
        if (def <= 0f || __instance.thePlantMaxHealth <= 0) return;

        float missingRatio = Mathf.Clamp01(1f - (float)__instance.thePlantHealth / __instance.thePlantMaxHealth);
        if (missingRatio > 0f)
        {
            float mult = Mathf.Max(0.1f, 1f - def * missingRatio);
            damage = Mathf.Max(1, Mathf.RoundToInt(damage * mult));
        }
    }

    private static void Postfix(Plant __instance)
    {
        if (!AbyssManager.Instance.IsInOldAbyss || __instance == null || __instance.damageAdder == null) return;
        float atk = AbyssManager.Instance.damage_lostHealth;
        if (atk <= 0f || __instance.thePlantMaxHealth <= 0) return;

        float missingRatio = Mathf.Clamp01(1f - (float)__instance.thePlantHealth / __instance.thePlantMaxHealth);
        __instance.ModifyDamage(PlantDamageAdder.Abyss_loseHealth, atk * missingRatio, false, new Il2CppSystem.Nullable<float>());
    }
}
