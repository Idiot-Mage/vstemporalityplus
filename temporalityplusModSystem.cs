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
using HarmonyLib;
using System.Collections.Generic;
using ProtoBuf;
using System.Security.Cryptography;

namespace temporalityplus;
public class temporalityplusModSystem : ModSystem{
	public const string harmonyID = "temporalityPatches";
	public readonly Harmony harmonyInstance = new Harmony(harmonyID);

	public override void Dispose(){
		if(harmonyInstance!=null){
			harmonyInstance.UnpatchAll("temporalityPatches");
		}
	}
	
	public static int correct = 12;
	int actualConfigVersion = correct;
	public class tpConfig{
        public int configVersion = correct;
        public bool rustCreaturesTakeHalfDamage = true;
        public bool enableWraith = true;
        public bool betterRiftward = true;
        public bool riftSpread = true;
        public bool riftExtraSpawns = true;
        public bool riftWeatherEffectsCaves = true;
        public bool lowStabilityExtraEffects = true;
        public float stabilityLossRateMultiplier = 1;
        public bool riftsSpawnDuringTempStorms = true;
    }
    
    public static tpConfig config;
    public override void Start(ICoreAPI api){
        harmonyInstance.PatchAll();
        
        try{
            config = api.LoadModConfig<tpConfig>("temporalityConfig.json");
            if(config==null){
                config = new tpConfig();
            }
            if(config!=null && config.configVersion!=actualConfigVersion){
                Mod.Logger.Error("Temporality Plus config out of date! Regenerating config. Values will be reset to default.");
                config = new tpConfig();
            }
            api.StoreModConfig<tpConfig>(config,"temporalityConfig.json");
        }catch(Exception e){
            Mod.Logger.Error("Couldnt load temporality config! Using default");
            Mod.Logger.Error(e);
            config = new tpConfig();
        }
        
        api.RegisterEntityBehaviorClass("temporalHandler", typeof(EntityBehaviorTemporalPlus));
		api.RegisterEntityBehaviorClass("temporalRust",typeof(temporalRust));
		api.RegisterEntityBehaviorClass("temporalWraith",typeof(temporalWraith));
        api.RegisterBlockEntityClass("riftbloom",typeof(RiftbloomBE));
        api.RegisterBlockEntityClass("riftbloom2",typeof(Riftbloom2BE));
        api.RegisterItemClass("fauxmateria",typeof(FauxmateriaItem));
        api.RegisterEntity("EntityMobilizedEidolon",typeof(EntityMobilizedEidolon));
        api.RegisterItemClass("unstablegear",typeof(UnstableGearItem));
        api.RegisterItemClass("temporalshard",typeof(TemporalShardItem));
        api.RegisterItemClass("temppickaxe",typeof(ItemTemppickaxe));
        api.RegisterItemClass("tempsword",typeof(ItemTempsword));
        api.RegisterItemClass("thunderclaprod",typeof(ItemThunderclap));
        api.RegisterEntityBehaviorClass("preferPlayerDamage",typeof(PreferPlayerDamageBehavior));
    }

    public static ICoreServerAPI tsapi;
    public override void StartServerSide(ICoreServerAPI api){
        tsapi = api;
        
        api.Event.RegisterGameTickListener(tempRift,100);
        api.Event.RegisterGameTickListener(blockReplacement,1000);
        api.Event.SaveGameLoaded += OnSaveGameLoading;
        api.Event.GameWorldSave += OnSaveGameSaving;
        
        /*fixed it :)
        api.Event.OnEntitySpawn += (entity) =>{
            string code = entity.Code?.Path ?? "";

            if(code.Contains("temporalwraith")){
                entity.AddBehavior(new temporalRust(entity));
            }
        };*/
    }

    public override void StartClientSide(ICoreClientAPI api){
        
    }
    
    [ProtoContract]
    public class RegrowingBlocks{
        [ProtoMember(1)]
        public BlockPos Pos;
        [ProtoMember(2)]
        public string Out;
        [ProtoMember(3)]
        public double LastTime;
    }
    
    List<RegrowingBlocks> regrowingBlocks;
    private void OnSaveGameLoading(){
        byte[] data = tsapi.WorldManager.SaveGame.GetData("regrowingBlocks");
        regrowingBlocks = data==null?new List<RegrowingBlocks>():SerializerUtil.Deserialize<List<RegrowingBlocks>>(data);
    }
    private void OnSaveGameSaving(){
        tsapi.WorldManager.SaveGame.StoreData("regrowingBlocks",SerializerUtil.Serialize(regrowingBlocks));
    }
    
    private void blockReplacement(float dt){
        List<RegrowingBlocks> todelete = new List<RegrowingBlocks>();
        
        if(tsapi==null || regrowingBlocks==null){return;}
        foreach(var block in regrowingBlocks){
            if(tsapi.World.Calendar.TotalHours-block.LastTime>24*2.5){
                IWorldChunk chunk = tsapi.World.BlockAccessor.GetChunkAtBlockPos(block.Pos.X,block.Pos.Y,block.Pos.Z);
                if(chunk==null){
                    continue;
                }
                
                Block b2 = tsapi.World.GetBlock(new AssetLocation("game", block.Out));
                if(block.Out=="none"){
                    tsapi.World.BlockAccessor.SetBlock(0,block.Pos);
                }else{
                    tsapi.World.BlockAccessor.SetBlock(b2.Id,block.Pos);
                }
                
                todelete.Add(block);
            }
        }
        
        foreach(var delete in todelete){
            regrowingBlocks.Remove(delete);
        }
    }
    
    private void tempRift(float dt){
        if(!config.riftSpread){return;}
        foreach(Rift rift in tsapi.ModLoader.GetModSystem<ModSystemRifts>().riftsById.Values){
            int neg1 = (RandomNumberGenerator.GetInt32(2)==1)?1:-1;
            int neg2 = (RandomNumberGenerator.GetInt32(2)==1)?1:-1;
            int neg3 = (RandomNumberGenerator.GetInt32(2)==1)?1:-1;
            int xx = RandomNumberGenerator.GetInt32(8)*neg1;
            int yy = RandomNumberGenerator.GetInt32(8)*neg2;
            int zz = RandomNumberGenerator.GetInt32(8)*neg3;
            
            BlockPos pos = new BlockPos((int)rift.Position.X+xx,(int)rift.Position.Y+yy,(int)rift.Position.Z+zz);
            Block block = tsapi.World.BlockAccessor.GetBlock(pos);
            string targblock = "";
            string outp = "";
            if(block.Id!=0){
                //TBH idk what else to do here, sorry
                if(block.Code.Path.StartsWith("soil-")){
                    targblock="devastatedsoil-0";
                    outp="soil-verylow-none";
                }
                /*if(block.Code.Path.StartsWith("rock-")){
                    targblock="drock";
                    outp="rock-obsidian";
                }*/
                if(block.Code.Path.StartsWith("tallgrass-")){
                    targblock="devastationgrowth-normal";
                    outp="none";
                }
                if(block.Code.Path.StartsWith("smallberrybush-") || block.Code.Path.StartsWith("largeberrybush-")){
                    targblock="devgrowth-thorns";
                    outp="leavesbranchy-grown-oak";
                }
                if(block.Code.Path.StartsWith("flower-")){
                    if(RandomNumberGenerator.GetInt32(20)==1 && config.riftExtraSpawns){
                        targblock="riftbloom";
                        outp="none";
                    }else{
                        targblock="devgrowth-shard";
                        outp="none";
                    }
                }
                if(block.Code.Path.StartsWith("crop-")){
                    if(RandomNumberGenerator.GetInt32(2)==1 && config.riftExtraSpawns){
                        targblock="riftbloom";
                        outp="none";
                    }else{
                        targblock="devgrowth-shard";
                        outp="none";
                    }
                }
                if(block.Code.Path.StartsWith("fern-")){
                    targblock="devgrowth-shrike";
                    outp="none";
                }              
                if(block.Code.Path.StartsWith("leavesbranchy-") || block.Code.Path.StartsWith("leaves-")){
                    targblock="devgrowth-bush";
                    outp="none";
                }
                if(block.Code.Path.StartsWith("gravel-")){
                    targblock="devastatedsoil-1";
                    outp="sludgygravel";
                }
                if(block.Code.Path.StartsWith("sand-")){
                    targblock="devastatedsoil-2";
                    outp="sludgygravel";
                }    
                if(block.Code.Path.StartsWith("log-")){
                    targblock="devastatedsoil-3";
                    outp="log-grown-aged-ud";
                }                
                
                if(targblock!=""){
                    Block b2;
                    if(targblock=="riftbloom"){
                        b2 = tsapi.World.GetBlock(new AssetLocation("temporalityplus", targblock));
                    }else{
                        b2 = tsapi.World.GetBlock(new AssetLocation("game", targblock));
                    }
                    
                    tsapi.World.BlockAccessor.SetBlock(b2.Id,pos);
                    regrowingBlocks.Add(new RegrowingBlocks{
                        Pos=pos,
                        Out=outp,
                        LastTime=tsapi.World.Calendar.TotalHours
                    });
                }
            }
        }
    }
}

[HarmonyPatch]
[HarmonyPatch(typeof(ModSystemRifts))]
public class ModSystemRiftsPatch{
    
    [HarmonyPrefix]
    [HarmonyPatch("canSpawnRiftAt")]
    public static bool Prefix_canSpawnRiftAt(BlockPos pos){
        var sd = temporalityplusModSystem.tsapi.ModLoader.GetModSystem<SystemTemporalStability>().StormData;
        if(!temporalityplusModSystem.config.riftsSpawnDuringTempStorms && sd.nowStormActive){
            return false;
        }
        
        float stability = temporalityplusModSystem.tsapi.ModLoader.GetModSystem<SystemTemporalStability>().GetTemporalStability(pos);
        if(stability<0.9f){
            return true;
        }
        return false;
    }
    
    [HarmonyPostfix]
    [HarmonyPatch("OnServerTick3s")]
    public static void Postfix_OnServerTick3s(float dt, ModSystemRifts __instance){
        if(!temporalityplusModSystem.config.riftExtraSpawns){return;}
        if(RandomNumberGenerator.GetInt32(10)!=1){return;}
        
        var field = AccessTools.Field(typeof(ModSystemRifts), "api");
        ICoreAPI api = (ICoreAPI)field.GetValue(__instance);
        
        var riftSystem = api.ModLoader.GetModSystem<ModSystemRifts>();
        var rifts = riftSystem?.riftsById;
        if(rifts == null) return;
        foreach(var rift in rifts.Values){
            if(RandomNumberGenerator.GetInt32(2)==0){continue;}
            bool canSpawn = false;
            foreach(var plr in api.World.AllOnlinePlayers){
                if(plr.Entity.ServerPos.DistanceTo(rift.Position)<=30){
                    canSpawn=true;
                }
            }
            if(!canSpawn){continue;}
            
            EntityProperties type = null;
            var sunpos = api.World.Calendar.GetSunPosition(rift.Position, api.World.Calendar.TotalDays);
            
            bool isDaytime = sunpos.Y >= 0;
            int a = Math.Max(1,RandomNumberGenerator.GetInt32(6));
            while(a>0){
                int n = RandomNumberGenerator.GetInt32(4);
                if(isDaytime){
                    switch(n){
                        case 0: type = api.World.GetEntityType(new AssetLocation("game:bowtorn-surface")); break;
                        case 1: type = api.World.GetEntityType(new AssetLocation("game:drifter-normal")); break;
                        case 2: type = api.World.GetEntityType(new AssetLocation("game:drifter-normal")); break;
                        case 3: type = api.World.GetEntityType(new AssetLocation("game:shiver-surface")); break;
                    }
                }else{
                    switch(n){
                        case 0: type = api.World.GetEntityType(new AssetLocation("game:bowtorn-corrupt")); break;
                        case 1: type = api.World.GetEntityType(new AssetLocation("game:drifter-corrupt")); break;
                        case 2: type = api.World.GetEntityType(new AssetLocation("game:drifter-corrupt")); break; 
                        case 3: type = api.World.GetEntityType(new AssetLocation("game:shiver-corrupt")); break;
                    }
                }
                
                Entity entity = api.World.ClassRegistry.CreateEntity(type);
                
                entity.ServerPos.SetPosWithDimension(rift.Position);
                entity.Pos.SetFrom(entity.ServerPos);
                entity.PositionBeforeFalling.Set(entity.ServerPos.X,entity.ServerPos.Y,entity.ServerPos.Z);
                entity.Attributes.SetString("origin","worldgen");
                api.World.SpawnEntity(entity);
                
                a--;
            }
        }
    }
}


[HarmonyPatch(typeof(BlockEntityRiftWard), "Initialize")]
public class Patch_RiftWard_Initialize{
    public static void Postfix(BlockEntityRiftWard __instance){
        if(!temporalityplusModSystem.config.betterRiftward){return;}
        
        var field = AccessTools.Field(typeof(BlockEntityRiftWard), "protectionDistance");
        field.SetValue(__instance, 90);
    }
}

[HarmonyPatch(typeof(BlockEntityRiftWard), "OnServerTick")]
public class Patch_RiftWard_ServerTick{
    public static void Postfix(BlockEntityRiftWard __instance){
        if(!temporalityplusModSystem.config.betterRiftward){return;}
        
        if(__instance.On){
            var api = temporalityplusModSystem.tsapi;
            
            var riftSystem = api.ModLoader.GetModSystem<ModSystemRifts>();
            var rifts = riftSystem?.riftsById;
            if(rifts == null) return;
            
            var pos = __instance.Pos.ToVec3d();
            bool destroyed = false;
            float r = 85;
            foreach(var rift in rifts.Values){
                if(rift.Position.DistanceTo(pos) > r){continue;}
                rift.DieAtTotalHours = api.World.Calendar.TotalHours;
                destroyed = true;
            }
            if (destroyed){
                riftSystem.BroadCastRifts();
            }
            
            r=r/2;
            foreach(var plr in api.World.AllOnlinePlayers){
                var temp = plr.Entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
                if(temp != null){
                    if(plr.Entity.ServerPos.DistanceTo(pos)<=r){
                        double a = 1;
                        if(plr.Entity.WatchedAttributes.GetString("characterClass")=="otherworlder"){
                            a = 2;
                        }
                        temp.OwnStability += 0.0075*a;
                    }
                }
            }
        }
    }
}

[HarmonyPatch(typeof(EntityBehaviorTemporalStabilityAffected), "OnGameTick")]
public class TempStabEffectTickPatch{
    public static void Prefix(EntityBehaviorTemporalStabilityAffected __instance){
        if(__instance.entity.WatchedAttributes.GetString("characterClass")=="otherworlder"){
            var accum = AccessTools.Field(typeof(EntityBehaviorTemporalStabilityAffected), "threeSecAccum");
            accum.SetValue(__instance,0);
        }
    }
}
