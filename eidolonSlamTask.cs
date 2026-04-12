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

public class AiTaskMobilizedSlam : AiTaskBaseTargetable{
    private int durationMs;
    private int releaseAtMs;
    private float projectileDamage;
    private int projectileDamageTier;
    private AssetLocation projectileCode;
    private AssetLocation creatureCode;
    public AiTaskMobilizedSlam(EntityAgent entity, JsonObject taskConfig, JsonObject aiConfig) : base(entity, taskConfig, aiConfig){
        this.durationMs = taskConfig["durationMs"].AsInt(1500);
        this.releaseAtMs = taskConfig["releaseAtMs"].AsInt(1000);
        this.projectileDamage = taskConfig["projectileDamage"].AsFloat(15f);
        this.projectileDamageTier = taskConfig["projectileDamageTier"].AsInt(4);
        this.projectileCode = AssetLocation.Create(taskConfig["projectileCode"].AsString("thrownstone-{rock}"), entity.Code.Domain);
        if (taskConfig["creatureCode"].Exists)
        {
            this.creatureCode = AssetLocation.Create(taskConfig["creatureCode"].AsString(null), entity.Code.Domain);
        }
    }
    
    public override bool ShouldExecute(){
        // React immediately on hurt, otherwise only 1/10 chance of execution
        if (rand.NextDouble() > 0.1f) return false;
        if (cooldownUntilMs > entity.World.ElapsedMilliseconds) return false;
        
        int range = 28;
        targetEntity = partitionUtil.GetNearestEntity(entity.Pos.XYZ, range, (e) => IsTargetableEntity(e, range), EnumEntitySearchType.Creatures);

        return targetEntity != null;
    }
    
    private bool didSpawn = false;
    private float accum = 0;
    public override void StartExecute(){
        base.StartExecute();
        accum=0;
        didSpawn=false;
    }
    
    public override bool ContinueExecute(float dt){
        base.ContinueExecute(dt);
        
        accum+=dt;
        int damage = 15;
        
        if(accum > releaseAtMs / 1000f && !didSpawn){
            didSpawn=true;
            // Damage and knockback nearby creatures
            partitionUtil.WalkEntities(entity.ServerPos.XYZ, 30f, (e) =>
            {
                if (e.EntityId == entity.EntityId || !e.IsInteractable) return true;
                if (!e.Alive || !e.OnGround) return true;
                double dist = e.Pos.DistanceTo(entity.ServerPos.XYZ);
                float attenuate = (float)dist;
                float dmg = damage;
                if(e is EntityPlayer){
                    dmg = 20;
                }else{
                    dmg = 6;
                }
                bool gotDamaged = e.ReceiveDamage(
                    new DamageSource()
                    {
                        Source = EnumDamageSource.Entity,
                        SourceEntity = entity,
                        Type = EnumDamageType.BluntAttack,
                        DamageTier = 4,
                        KnockbackStrength = 0
                    }, dmg
                );
                
                float kbStrength = GameMath.Clamp(5f, 0, 5);
                // Opposite dir to pull you *towards* the eidolon >:D
                Vec3d dir = (entity.Pos.XYZ - e.Pos.XYZ).Normalize();
                dir.Y = 0.6f;
                float factor = kbStrength * GameMath.Clamp((1 - e.Properties.KnockbackResistance) / 10f, 0, 1);

                e.WatchedAttributes.SetFloat("onHurtDir", (float)Math.Atan2(dir.X, dir.Z));
                e.WatchedAttributes.SetDouble("kbdirX", dir.X * factor);
                e.WatchedAttributes.SetDouble("kbdirY", dir.Y * factor);
                e.WatchedAttributes.SetDouble("kbdirZ", dir.Z * factor);
                e.WatchedAttributes.SetInt("onHurtCounter", e.WatchedAttributes.GetInt("onHurtCounter") + 1);
                e.WatchedAttributes.SetFloat("onHurt", 0.01f); // Causes the client to be notified
                
                return true;
            },EnumEntitySearchType.Creatures);
            
            
            //no clue why this doesnt work but whatever
            //entity.World.Api.ModLoader.GetModSystem<ScreenshakeToClientModSystem>().ShakeScreen(entity.Pos.XYZ, 1, 28);
            /*
             * i was also going to have him spawn some projectiles but im kinda tired of working on this
             * i can see why nobody makes mods that add new enemies
             */
        }
        
        return accum<durationMs/1000f;
    }
    
    
    
    private void spawnProjectile(float dx, float dy, float dz)
    {
        var loc = projectileCode.Clone();
        string rocktype = "granite";
        var ba = entity.World.BlockAccessor;
        var mc = ba.GetMapChunkAtBlockPos(entity.Pos.AsBlockPos);
        if (mc != null)
        {
            int lz = (int)entity.Pos.Z % GlobalConstants.ChunkSize;
            int lx = (int)entity.Pos.X % GlobalConstants.ChunkSize;
            var rockBlock = entity.World.Blocks[mc.TopRockIdMap[lz * GlobalConstants.ChunkSize + lx]];
            rocktype = rockBlock.Variant["rock"] ?? "granite";
        }
        loc.Path = loc.Path.Replace("{rock}", rocktype);


        EntityProperties type = entity.World.GetEntityType(loc);
        var entitypr = entity.World.ClassRegistry.CreateEntity(type) as EntityThrownStone;

        entitypr.FiredBy = entity;
        entitypr.Damage = projectileDamage;
        entitypr.DamageTier = projectileDamageTier;
        entitypr.ProjectileStack = new ItemStack(entity.World.GetItem(new AssetLocation("stone-" + rocktype)));
        entitypr.NonCollectible = true;
        entitypr.VerticalImpactBreakChance = 1f;
        entitypr.ImpactParticleSize = 1.5f;
        entitypr.ImpactParticleCount = 30;

        entitypr.Pos.SetPosWithDimension(entity.Pos.XYZ.Add(dx, dy, dz));
        entitypr.World = entity.World;
        entity.World.SpawnEntity(entitypr);
        
        entitypr.Pos.Motion = new Vec3d(0,0.5,0);
    }

    private void spawnCreature(float dx, float dy, float dz)
    {
        EntityProperties type = entity.World.GetEntityType(creatureCode);
        Entity entitypr = entity.World.ClassRegistry.CreateEntity(type);
        entitypr.Pos.SetPosWithDimension(entity.Pos.XYZ.Add(dx, dy, dz));
        entitypr.World = entity.World;
        entity.World.SpawnEntity(entitypr);
    }
}
