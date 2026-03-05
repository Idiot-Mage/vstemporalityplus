using Vintagestory.API.Client;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Util;
using Vintagestory.API.Datastructures;
using temporalityplus;

internal class RiftbloomBE : BlockEntity{
    public override void Initialize(ICoreAPI api){
        base.Initialize(api);
        RegisterGameTickListener(OnGameTick,50);
    }
    
    public void OnGameTick(float dt){
        var sunpos = Api.World.Calendar.GetSunPosition(new Vec3d(Pos.X,Pos.Y,Pos.Z), Api.World.Calendar.TotalDays);
        if(sunpos.Y <= 0){
            Block b = Api.World.GetBlock(new AssetLocation("temporalityplus","riftbloom2"));
            temporalityplusModSystem.tsapi.World.BlockAccessor.SetBlock(b.Id,Pos);
        }
    }
}

internal class Riftbloom2BE : BlockEntity{
    public override void Initialize(ICoreAPI api){
        base.Initialize(api);
        RegisterGameTickListener(OnGameTick,50);
    }
    
    public void OnGameTick(float dt){
        var sunpos = Api.World.Calendar.GetSunPosition(new Vec3d(Pos.X,Pos.Y,Pos.Z), Api.World.Calendar.TotalDays);
        if(sunpos.Y >= 0){
            Block b = Api.World.GetBlock(new AssetLocation("temporalityplus","riftbloom"));
            temporalityplusModSystem.tsapi.World.BlockAccessor.SetBlock(b.Id,Pos);
        }
    }
}
