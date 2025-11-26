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
using temporalityplus;

public class EntityBehaviorTemporalPlus : EntityBehavior{
	public override string PropertyName() => "temporalHandler";
	
	public EntityBehaviorTemporalPlus(Entity entity): base(entity){
	}
	
	int spawnTimer = 0;
	public override void OnGameTick(float deltaTime){
        if(entity==null){return;}
        
        BlockPos ebp = new BlockPos((int)entity.ServerPos.X,(int)entity.ServerPos.Y,(int)entity.ServerPos.Z);
        
        string rift = temporalityplusModSystem.tsapi.ModLoader.GetModSystem<ModSystemRiftWeather>().CurrentPattern.Code;
        var stormData = temporalityplusModSystem.tsapi.ModLoader.GetModSystem<SystemTemporalStability>().StormData;
        float stabAm = temporalityplusModSystem.tsapi.ModLoader.GetModSystem<SystemTemporalStability>().GetTemporalStability(ebp);
        EntityBehaviorTemporalStabilityAffected stab = entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
        
        if(stormData!=null){
            double strength = stormData.stormGlitchStrength;
            double amount = 0;
            if(strength<0.67){
                amount=0.05;
                //Mod.Logger.Notification("light");
            }
            if(strength>=0.67 && strength<0.9){
                amount=0.1;
                //Mod.Logger.Notification("medium");
            }
            if(strength>=0.9){
                amount=0.15;
                //Mod.Logger.Notification("heavy");
            }
            
            if(stormData.nowStormActive){
                stab.TempStabChangeVelocity-=amount;
                if(temporalityplusModSystem.config.enableWraith){
                    spawnTimer++;
                }
                
                if(spawnTimer>=2000){
                    spawnTimer=0;
                    if(RandomNumberGenerator.GetInt32(2)==1){
                        Random r = new Random();
                        EntityProperties type = entity.World.GetEntityType(new AssetLocation("temporalityplus:temporalwraith"));
                        Entity entity2 = entity.World.ClassRegistry.CreateEntity(type);
                        entity.World.SpawnEntity(entity2);
                        
                        int rngx = r.Next((int)entity.ServerPos.X-25,(int)entity.ServerPos.X+25);
                        int rngy = r.Next((int)entity.ServerPos.Y,(int)entity.ServerPos.Y+5);
                        int rngz = r.Next((int)entity.ServerPos.Z-25,(int)entity.ServerPos.Z+25);
                        Vec3d spawnPos = new Vec3d(rngx,rngy,rngz);
                        
                        entity2.ServerPos.SetPosWithDimension(spawnPos);
                        entity2.Pos.SetFrom(entity2.ServerPos);
                        entity2.PositionBeforeFalling.Set(entity2.ServerPos.X,entity2.ServerPos.Y,entity2.ServerPos.Z);
                        entity2.Attributes.SetString("origin","worldgen");
                    }
                }
            }else if(entity.Pos.Y>temporalityplusModSystem.tsapi.World.SeaLevel-5 && stabAm<0.9f){
                switch(rift){
                    case "low":
                        stab.TempStabChangeVelocity -= 0.02;
                    break;
                    case "medium":
                        stab.TempStabChangeVelocity -= 0.035;
                    break;
                    case "high":
                        stab.TempStabChangeVelocity -= 0.05;
                    break;
                    case "veryhigh":
                        stab.TempStabChangeVelocity -= 0.075;
                    break;
                    case "apocalyptic":
                        stab.TempStabChangeVelocity -= 0.1;
                    break;
                }
            }
        }
    }
}
