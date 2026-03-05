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
	
	private float spawnTimer = 0;
    private float timer1 = 0;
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
            
            if(temporalityplusModSystem.config.harderStabilityLoss){
                amount+=0.065;
            }
            
            if(stormData.nowStormActive){
                stab.TempStabChangeVelocity-=amount;
                if(temporalityplusModSystem.config.enableWraith){
                    spawnTimer+=deltaTime;
                }
                
                if(spawnTimer>=60){
                    spawnTimer=0;
                    if(RandomNumberGenerator.GetInt32(2)==1 || RandomNumberGenerator.GetInt32(3)==1){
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
            }else if(stabAm<0.9f){
                float am2 = 0;
                switch(rift){
                    case "low":
                        am2 = 0.02f;
                    break;
                    case "medium":
                        am2 = 0.035f;
                    break;
                    case "high":
                        am2 = 0.05f;
                    break;
                    case "veryhigh":
                        am2 = 0.075f;
                    break;
                    case "apocalyptic":
                        am2 = 0.1f;
                    break;
                }
                
                if(temporalityplusModSystem.config.harderStabilityLoss){
                    am2 += 0.05f;
                }
                
                if(entity.Pos.Y>temporalityplusModSystem.tsapi.World.SeaLevel-5){
                    stab.TempStabChangeVelocity -= am2;
                }else if(temporalityplusModSystem.config.riftWeatherEffectsCaves){
                    stab.TempStabChangeVelocity -= am2;
                }
            }
        }
        
        //compat with class overhauls malefactor
        if(temporalityplusModSystem.tsapi.ModLoader.IsModEnabled("classoverhaul")){
            //dont make fun of this if statement pls its like 2am
            if(entity.WatchedAttributes.GetString("characterClass")=="malefactor" && (rift=="low" || rift=="medium" || rift=="high" || rift=="veryhigh" || rift=="apocalyptic")){
                stab.TempStabChangeVelocity*=0.5f;
            }
        }
        
        string[] statId = new string[22]{
            "walkspeed",
            "rustyGearDropRate",
            "miningSpeedMul",
            "oreDropRate",
            "armorDurabilityLoss",
            "animalSeekingRange",
            "healingeffectivness",
            "jumpHeightMul",
            "hungerrate",
            "meleeWeaponsDamage",
            "rangedWeaponsAcc",
            "bowDrawingStrength",
            "wholeVesselLootChance",
            "animalLootDropRate",
            "animalHarvestingTime",
            "forageDropRate",
            "mechanicalsDamage",
            "temporalGearTLRepairCost",
            "oreLootDropMul",
            "rangedWeaponsDamage",
            "vesselContentsDropRate",
            "wildCropDropRate"
        };
        double stability = entity.WatchedAttributes.GetDouble("temporalStability");
        if(stability<=0.33 && temporalityplusModSystem.config.lowStabilityExtraEffects){
            timer1 += deltaTime;
            if(timer1>=5){
                for(int i=0; i<statId.Length; i++){
                    float n1 = ((float)RandomNumberGenerator.GetInt32(100)/100)*-1f;
                    if(RandomNumberGenerator.GetInt32(3)==1){
                        n1*=-1;
                    }
                    
                    if(statId[i]=="hungerrate"){
                        n1*=-1;
                    }
                    entity.Stats.Set(statId[i],"temporalityplus:rng"+i.ToString(),n1);
                }
                
                timer1=0;
            }
        }else{
            for(int i=0; i<statId.Length; i++){
                entity.Stats.Set(statId[i],"temporalityplus:rng"+i.ToString(),0);
            }
        }
        
        EntityPlayer ep = entity as EntityPlayer;
        IPlayer ip = ep.Player;
        if(ip!=null){
            var inv = ip.InventoryManager.GetOwnInventory(GlobalConstants.characterInvClassName);
            if(inv!=null){
                var neckSlot = inv[(int)EnumCharacterDressType.Neck];
                if(neckSlot?.Itemstack?.Collectible?.Code.Path == "clothes-neck-gear-amulet-temporal"){
                    stab.TempStabChangeVelocity*=0.8f;
                }
                
                if(neckSlot?.Itemstack?.Collectible?.Code.Path == "clothes-neck-gear-amulet-rusty"){
                    stab.TempStabChangeVelocity*=0.9f;
                }
            }
        }
    }
}
