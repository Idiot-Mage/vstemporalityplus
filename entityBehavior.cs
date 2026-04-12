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
using temporalityplus;

public class PreferPlayerDamageBehavior : EntityBehavior{
    public override string PropertyName() => "preferPlayerDamage";
    public PreferPlayerDamageBehavior(Entity entity) : base(entity){
        EntityBehaviorHealth health = entity.GetBehavior<EntityBehaviorHealth>();
        //dont check for null so we know if we messed up the json
        health.onDamaged+=reduceDamage;
    }
    
    private float reduceDamage(float damage,DamageSource source){
        if(!temporalityplusModSystem.config.rustCreaturesTakeHalfDamage){return damage;}
        
        Entity causeEntity = source.GetCauseEntity();
        if(causeEntity == null || source.Type==EnumDamageType.Heal){
            return damage;
        }
        
        if(!(causeEntity is EntityPlayer)){
            damage*=0.3f;
        }
        return damage;
    }
}

public class temporalWraith : EntityBehavior{
    public override string PropertyName() => "temporalWraith";

    EntityPlayer target;
    int updateTime = 0;
    int ex = 0;
    public temporalWraith(Entity entity) : base(entity){
        EntityBehaviorHealth health = entity.GetBehavior<EntityBehaviorHealth>();
        //dont check for null so we know if we messed up the json
        health.onDamaged+=Knockback;
    }
    
    private float kbTime = 0;
    private float Knockback(float damage,DamageSource source){
        Random r = new Random();
        kbTime = 0.5f+r.Next(2);
        if(r.Next(2)==1){
            ex=-1;
        }else{
            ex=1;
        }
        return damage;
    }
    
    private double angle = 0;
    public override void OnGameTick(float dt){
        base.OnGameTick(dt);
        if(target!=null){
            updateTime++;
            if(updateTime>120){
                target=null;
                updateTime=0;
                return;
            }
            double dist = entity.ServerPos.DistanceTo(target.ServerPos.XYZ);
            double speed = Math.Clamp(dist/35,0.025,1);
            Vec3d dir = (target.ServerPos.XYZ-entity.ServerPos.XYZ).Normalize();
            
            entity.ServerPos.Yaw = (float)Math.Atan2(dir.X,dir.Z);
            entity.Pos.Yaw = (float)Math.Atan2(dir.X,dir.Z);
            
            dir*=speed;
            if(dist>0.5 && kbTime<=0){
                angle=0;
                entity.ServerPos.Add(dir.X,dir.Y,dir.Z);
                entity.Pos.SetPos(entity.ServerPos.X,entity.ServerPos.Y,entity.ServerPos.Z);
            }
            
            if(kbTime>0){
                kbTime-=dt;
                angle+=(dt*5)*ex;
                entity.ServerPos.Add((dir.X + Math.Cos(angle))/2,-dir.Y,(dir.Z + Math.Sin(angle))/2);
            }
        }else{
            EntityPlayer t =  entity.World.NearestPlayer(entity.ServerPos.X,entity.ServerPos.Y,entity.ServerPos.Z).Entity;
            if(t!=null){
                target = t;
                updateTime = 0;
            }
        }
        
        var stormData = temporalityplusModSystem.tsapi.ModLoader.GetModSystem<SystemTemporalStability>().StormData;
        if(stormData!=null && !stormData.nowStormActive){
            double close = 100;
            EntityPlayer nt = null;
            
            if(target==null || target.WatchedAttributes.GetString("characterClass")!="otherworlder"){
                foreach(IPlayer plr in entity.Api.World.AllOnlinePlayers){
                    if(plr.Entity.WatchedAttributes.GetString("characterClass")=="otherworlder"){
                        double n = plr.Entity.ServerPos.DistanceTo(entity.ServerPos);
                        if(n < close){
                            close=n;
                            nt = plr.Entity;
                        }
                    }
                }
                
                if(nt!=null){
                    target = nt;
                }else{
                    entity.Die();
                }
            }
        }
    }
}


public class temporalRust : EntityBehavior{
    public override string PropertyName() => "temporalRust";

    public temporalRust(Entity entity) : base(entity){
        EntityBehaviorHealth health = entity.GetBehavior<EntityBehaviorHealth>();
        //if(health!=null){ we want this to cause an error to let us know if we did it wrong on accident
            health.onDamaged+=reduceDamage;
        //}
    }

    private float reduceDamage(float damage,DamageSource source){
        if(!temporalityplusModSystem.config.rustCreaturesTakeHalfDamage){return damage;}
        
        Entity causeEntity = source.GetCauseEntity();
        if(causeEntity == null || source.Type==EnumDamageType.Heal){
            return damage;
        }
        
        if(causeEntity is EntityPlayer plyr){
            ItemSlot slot = plyr.RightHandItemSlot;
            ItemStack stack = slot?.Itemstack;
            if(stack!=null){
                if(stack.Collectible.Attributes?["tags"]?.AsArray<string>()?.Contains("temporalWeapon") == true){
                    return damage;
                }
                
                AssetLocation asset = stack.Collectible.Code;
                if(!asset.Path.Contains("falx") && !asset.Path.Contains("bow")){
                    return damage*0.5f;
                }
                if(asset.Path.Contains("bow")){
                    return damage*0.7f;
                }
            }
        }else{
            damage*=0.5f;
        }
        return damage;
    }
}
