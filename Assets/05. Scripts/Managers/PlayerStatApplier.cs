//using UnityEngine;

//public static class PlayerStatApplier
//{
//    public static void Apply(PlayerController controller)
//    {
//        if (controller == null || !controller.UsePlayerDataV2)
//            return;

//        PlayerDataV2 data = controller.PlayerDataV2;
//        if (data == null)
//            return;

//        ApplyMaxHealth(controller, data);
//        ApplyAttackRange(controller, data);
//        ApplySkillCooldowns(controller, data);
//    }

//    private static void ApplyMaxHealth(PlayerController controller, PlayerDataV2 data)
//    {
//        float newMax = data.FinalMaxHealth;
//        if (newMax <= 0f)
//            return;

//        float prevMax = controller.maxHealth;
//        controller.maxHealth = newMax;

//        if (prevMax <= 0f)
//        {
//            controller.health = newMax;
//            return;
//        }

//        float delta = newMax - prevMax;
//        if (delta > 0f)
//            controller.health = Mathf.Min(controller.maxHealth, controller.health + delta);
//        else if (controller.health > controller.maxHealth)
//            controller.health = controller.maxHealth;
//    }

//    private static void ApplyAttackRange(PlayerController controller, PlayerDataV2 data)
//    {
//        if (controller.skillManager == null || controller.skillManager.slots == null)
//            return;

//        if (controller.skillManager.slots.Count <= PlayerDataV2.AutoAttackSlot)
//            return;

//        s_BasicAttack autoAttack = controller.skillManager.slots[PlayerDataV2.AutoAttackSlot].skill as s_BasicAttack;
//        if (autoAttack == null)
//            return;

//        autoAttack.Range = data.FinalAttackRange;
//    }

//    private static void ApplySkillCooldowns(PlayerController controller, PlayerDataV2 data)
//    {
//        if (controller.skillManager == null || controller.skillManager.slots == null)
//            return;

//        for (int i = 0; i < controller.skillManager.slots.Count; i++)
//        {
//            controller.skillManager.slots[i].baseCoolDown = data.GetSkillFinalCooldown(i);
//        }
//    }
//}
