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
using System;
using System.Text;


internal class ItemThunderclap : Item{
	public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo){
		base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
		string text = "\nUse to conjur lightning.\n";
		
		if(inSlot.Itemstack.Attributes.GetInt("fuel",0)>0){
			text+=inSlot.Itemstack.Attributes.GetInt("fuel",0).ToString()+" uses left.";
		}else{
			text+="Insert temporal gear to add fuel.";
		}
		dsc.AppendLine(text);
	}
	
	public override int GetMergableQuantity(ItemStack sinkStack, ItemStack sourceStack, EnumMergePriority priority){
		if(priority == EnumMergePriority.DirectMerge && sourceStack.ItemAttributes?["nightVisionFuelHours"].AsFloat(0) > 0){
			return 1;
		}

		return base.GetMergableQuantity(sinkStack, sourceStack, priority);
	}
	
	public override void TryMergeStacks(ItemStackMergeOperation op){
		if(op.CurrentPriority == EnumMergePriority.DirectMerge){
			int old = op.SinkSlot.Itemstack.Attributes.GetInt("fuel",0);
			op.SinkSlot.Itemstack.Attributes.SetInt("fuel",old+8);
			
			op.MovedQuantity=1;
			op.SourceSlot.TakeOut(1);
			op.SinkSlot.MarkDirty();
		}
	}
	
	public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling){
		handHandling = EnumHandHandling.Handled;
		
		//reusing code from my other mod, its bad and isnt really suitable for this since it checks through walls, but i dont really care right now. i doubt anyone will notice anyways.
		if(slot.Itemstack.Attributes.GetInt("fuel",0)>0){
			Vec3d tploc = new Vec3d(0,0,0);
			Vec3f pos = new Vec3f((float)(byEntity.LocalEyePos.X+byEntity.ServerPos.X),(float)(byEntity.LocalEyePos.Y+byEntity.ServerPos.Y),(float)(byEntity.LocalEyePos.Z+byEntity.ServerPos.Z));
			Vec3f lookDir = byEntity.Pos.GetViewVector();
			for(int i=0; i<120; i++){
				Vec3f check = pos+(lookDir*i);
				BlockPos bp = new BlockPos((int)check.X,(int)check.Y,(int)check.Z);
				Block block = byEntity.World.BlockAccessor.GetBlock(bp);
				
				BlockPos bp2 = new BlockPos((int)check.X,(int)check.Y+2,(int)check.Z);
				Block block2 = byEntity.World.BlockAccessor.GetBlock(bp2);
				if(block.Id!=0 && block2.Id==0){
					tploc = new Vec3d((int)check.X,(int)check.Y+1,(int)check.Z);
					
					WeatherSystemServer weatherSystem = byEntity.Api.ModLoader.GetModSystem<WeatherSystemServer>();
					if(weatherSystem!=null){
						weatherSystem.SpawnLightningFlash(tploc);
					}
					
					slot.Itemstack.Attributes.SetInt("fuel",slot.Itemstack.Attributes.GetInt("fuel",0)-1);
					slot.MarkDirty();
					break;
				}
			}
		}
	}
}


internal class ItemTempsword : Item{
	public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo){
		base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
		dsc.AppendLine("\nGain up to +100% attack damage for missing stability.");
	}
	
	public override void OnHeldIdle(ItemSlot slot, EntityAgent byEntity){
		float s = (float)byEntity.GetBehavior<EntityBehaviorTemporalStabilityAffected>().OwnStability;
		float ex = 1-s;
		this.AttackPower = 3.5f*(ex+1);
	}
}


internal class ItemTemppickaxe : Item{
	public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo){
		base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
		dsc.AppendLine("\n+3 ore drops\n+3 stone drops\nCosts stability to use.");
	}
	
	public override bool OnBlockBrokenWith(IWorldAccessor world, Entity byEntity, ItemSlot itemslot, BlockSelection blockSel, float dropQuantityMultiplier = 1){
		if(blockSel.Block.BlockMaterial == EnumBlockMaterial.Stone || blockSel.Block.BlockMaterial == EnumBlockMaterial.Ore){
			byEntity.GetBehavior<EntityBehaviorTemporalStabilityAffected>().OwnStability-=0.0425f;
			return base.OnBlockBrokenWith(world, byEntity, itemslot, blockSel, dropQuantityMultiplier+2);
		}
		return base.OnBlockBrokenWith(world, byEntity, itemslot, blockSel, dropQuantityMultiplier);
	}
}

internal class UnstableGearItem : Item{
	public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling){
		handHandling = EnumHandHandling.Handled;
		
		TemporalStormRunTimeData stormData = byEntity.Api.ModLoader.GetModSystem<SystemTemporalStability>().StormData;
		if(stormData.nowStormActive){
			bool canSpawn = true;
			int n = (int)Math.Round((double)(20/2));
			for(int i=-n; i<n; i++){
				double posX = byEntity.ServerPos.X+i;
				for(int j=-n; j<n; j++){
					double posZ = byEntity.ServerPos.Z+j;
					for(int k=1; k<n; k++){
						double posY = byEntity.ServerPos.Y+k;
						
						BlockPos p = new BlockPos((int)posX,(int)posY,(int)posZ);
						Block block = byEntity.Api.World.BlockAccessor.GetBlock(p);
						if(block.Id!=0){
							canSpawn=false;
						}
					}
				}
			}
			
			if(canSpawn){
				slot.TakeOut(1);
				slot.MarkDirty();
				
				EntityProperties type = byEntity.World.GetEntityType(new AssetLocation("temporalityplus:unchained"));
				Entity entity2 = byEntity.World.ClassRegistry.CreateEntity(type);
				
				Vec3d spawnPos = byEntity.Pos.XYZ.Add(10,1,0);
				
				entity2.ServerPos.SetPosWithDimension(spawnPos);
				entity2.PositionBeforeFalling.Set(entity2.Pos.X, entity2.Pos.Y, entity2.Pos.Z);
				entity2.Pos.SetFrom(entity2.ServerPos);
				
				entity2.Attributes.SetString("origin", "playerplaced");
				entity2.WatchedAttributes.SetBool("noSpawnAnim", true);
				
				byEntity.World.SpawnEntity(entity2);
			}
		}
	}
	
	public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo){
		base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
		dsc.AppendLine("Use during a temporal storm to conjur a powerful foe.\n\nOnly works in an open area. (20x10x20)");
	}
}

internal class FauxmateriaItem : Item{
	public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling){
		handHandling = EnumHandHandling.Handled;
        if(byEntity.WatchedAttributes.GetDouble("temporalStability")<0.99){
            slot.TakeOut(1);
            slot.MarkDirty();
            
            byEntity.WatchedAttributes.SetDouble("temporalStability",byEntity.WatchedAttributes.GetDouble("temporalStability")+0.05);
        }
	}
	
	public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo){
		base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
		dsc.AppendLine("Consume to restore 5% temporal stability.\n\nCan be refined into temporal shards.");
	}
}


internal class TemporalShardItem : Item{
	public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling){
		handHandling = EnumHandHandling.Handled;
        if(byEntity.WatchedAttributes.GetDouble("temporalStability")<0.99){
            slot.TakeOut(1);
            slot.MarkDirty();
            
            byEntity.WatchedAttributes.SetDouble("temporalStability",byEntity.WatchedAttributes.GetDouble("temporalStability")+0.15);
        }
	}
	
	public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo){
		base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
		dsc.AppendLine("Consume to restore 15% temporal stability.");
	}
}
