using Vintagestory.API.Client;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;
using System.Security.Cryptography;
using System;
using System.Text;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Util;
using Vintagestory.API.Datastructures;
using System.Collections.Generic;
using System.Security.Cryptography;


public class AiTaskMobilizedMelee2 : AiTaskMeleeAttack{
    public AiTaskMobilizedMelee2(EntityAgent entity, JsonObject taskConfig, JsonObject aiConfig) : base(entity, taskConfig, aiConfig){
        this.attackRange = 4.25f;
        this.turnToTarget = true;
    }
    
    protected override void attackTarget(){
        var pos = entity.Pos.XYZ;
        // Damage and knockback all nearby creatures
        partitionUtil.WalkEntities(pos, 6f, (e) =>
        {
            if (e.EntityId == entity.EntityId || !e.IsInteractable) return true;
            if (!e.Alive) return true;
            if (!hasDirectContact(e, minDist, minVerDist)) return true;

            e.ReceiveDamage(
                new DamageSource()
                {
                    Source = EnumDamageSource.Entity,
                    SourceEntity = entity,
                    Type = damageType,
                    DamageTier = damageTier,
                    KnockbackStrength = knockbackStrength / 2f
                },
                damage * GlobalConstants.CreatureDamageModifier
            );

            return true;
        }, EnumEntitySearchType.Creatures);



    }

    protected override bool hasDirectContact(Entity targetEntity, float minDist, float minVerDist){
        Cuboidd targetBox = targetEntity.SelectionBox.ToDouble().Translate(targetEntity.Pos.X, targetEntity.Pos.Y, targetEntity.Pos.Z);
        tmpPos.Set(entity.Pos).Add(0, entity.SelectionBox.Y2 / 2, 0).Ahead(entity.SelectionBox.XSize / 2, 0, entity.Pos.Yaw);
        double dist = targetBox.ShortestDistanceFrom(tmpPos);
        double vertDist = Math.Abs(targetBox.ShortestVerticalDistanceFrom(tmpPos.Y));
        if (dist >= minDist || vertDist >= minVerDist) return false;

        return true;
    }
}



public class AiTaskMobilizedMelee : AiTaskMeleeAttack{
    private int durationMs;
    public AiTaskMobilizedMelee(EntityAgent entity, JsonObject taskConfig, JsonObject aiConfig) : base(entity, taskConfig, aiConfig){
        this.turnToTarget = true;
        this.durationMs = taskConfig["durationMs"].AsInt(1500);
    }
    
    private float accum = 0;
    private bool moving = false;
    private void MoveToTarg(){
        Vec3d dir = (targetEntity.ServerPos.XYZ-entity.ServerPos.XYZ).Normalize();
        double mag = targetEntity.ServerPos.DistanceTo(entity.ServerPos);
        double n = Math.Min(1,Math.Max(0.05,mag/10));
        
        entity.ServerPos.Motion.X = dir.X * n;
        entity.ServerPos.Motion.Z = dir.Z * n;
    }
    
    public override bool ContinueExecute(float dt){
        base.ContinueExecute(dt);
        if(moving){
            MoveToTarg();
        }
        accum+=dt;
        return accum<durationMs/1000f;
    }
    
    public override void StartExecute(){
        base.StartExecute();
        entity.ServerPos.Motion.Y = 0.12;
        moving=true;
        accum=0;
    }
    
    protected override void attackTarget(){
        var pos = entity.Pos.XYZ;
        // Damage and knockback all nearby creatures
        partitionUtil.WalkEntities(pos, 3.5f, (e) =>
        {
            if (e.EntityId == entity.EntityId || !e.IsInteractable) return true;
            if (!e.Alive) return true;
            if (!hasDirectContact(e, minDist, minVerDist)) return true;
            
            //why is this the only way to check for if a player is using a shield
            if(e is EntityPlayer player){
                ItemSlot slot = player.LeftHandItemSlot;
                ItemStack stack = slot?.Itemstack;
                if(stack!=null){
                    AssetLocation asset = stack.Collectible.Code;
                    if(asset.Path.Contains("shield") && player.Controls.Sneak && !player.Controls.RightMouseDown){
                        damage=5;
                    }else{
                        damage=25;
                    }
                }
                
                player.Controls.Sneak=false;
                player.Controls.RightMouseDown=false;
            }else{
                damage=25;
            }
            
            e.ReceiveDamage(
                new DamageSource()
                {
                    Source = EnumDamageSource.Entity,
                    SourceEntity = entity,
                    Type = damageType,
                    DamageTier = damageTier,
                    KnockbackStrength = knockbackStrength
                },
                damage * GlobalConstants.CreatureDamageModifier
            );
            
            moving=false;
            
            return true;
        }, EnumEntitySearchType.Creatures);
    }

    protected override bool hasDirectContact(Entity targetEntity, float minDist, float minVerDist){
        Cuboidd targetBox = targetEntity.SelectionBox.ToDouble().Translate(targetEntity.Pos.X, targetEntity.Pos.Y, targetEntity.Pos.Z);
        tmpPos.Set(entity.Pos).Add(0, entity.SelectionBox.Y2 / 2, 0).Ahead(entity.SelectionBox.XSize / 2, 0, entity.Pos.Yaw);
        double dist = targetBox.ShortestDistanceFrom(tmpPos);
        double vertDist = Math.Abs(targetBox.ShortestVerticalDistanceFrom(tmpPos.Y));
        if (dist >= minDist || vertDist >= minVerDist) return false;

        return true;
    }
}
