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

public class EntityMobilizedEidolon : EntityAgent{
    EntityBehaviorHealth bHealth;
    TemporalStormRunTimeData stormData;
    
    static EntityMobilizedEidolon(){
        AiTaskRegistry.Register<AiTaskMobilizedMelee>("mobilizedmelee");
        AiTaskRegistry.Register<AiTaskMobilizedMelee2>("mobilizedmelee2");
        AiTaskRegistry.Register<AiTaskMobilizedSlam>("mobilizedslam");
    }
    
    public override void Initialize(EntityProperties properties, ICoreAPI api, long InChunkIndex3d){
        base.Initialize(properties,api,InChunkIndex3d);
        WatchedAttributes.SetBool("showHealthbar", true);
        AllowDespawn = false;
        
        if(api.Side == EnumAppSide.Server){
            bHealth = GetBehavior<EntityBehaviorHealth>();
            stormData = Api.ModLoader.GetModSystem<SystemTemporalStability>().StormData;
        }
    }
    
    public override void OnGameTick(float dt){
        if(Api is ICoreClientAPI capi){
            GetBehavior<EntityBehaviorBoss>().ShouldPlayTrack =  Alive && capi.World.Player.Entity.Pos.DistanceTo(this.Pos)<28;
        }
        
        if(stormData!=null && !stormData.nowStormActive){
            this.Die(EnumDespawnReason.Expire);
        }
        base.OnGameTick(dt);
    }
    
    public override void OnEntitySpawn(){
        base.OnEntitySpawn();
    }
}
