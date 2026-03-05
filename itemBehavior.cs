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
		dsc.AppendLine("Consume to restore 5% temporal stability.\n\nCan also be used in forging temporal gears.");
	}
}
