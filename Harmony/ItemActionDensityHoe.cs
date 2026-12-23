using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

public class ItemActionDensityHoe : ItemActionDynamicMelee
{
    private static readonly Dictionary<long, float> AppliedAttackTimes =
        new Dictionary<long, float>();

    public enum DensityAction : byte
    {
        LevelAray,
        FillDensity
    }

    private string SoundHoe = string.Empty;

    private DensityAction ActionType = DensityAction.LevelAray;

    public float GetBlockRange() => BlockRange;

    public override void ReadFrom(DynamicProperties _props)
    {
        _props.ParseString("SoundHoe", ref SoundHoe);
        string type = DensityAction.LevelAray.ToString();
        _props.ParseString("ActionType", ref type);
        ActionType = EnumUtils.Parse(type,
            DensityAction.LevelAray, true);
        base.ReadFrom(_props);
    }

    public override void hitTarget(
        ItemActionData action,
        WorldRayHitInfo hitInfo,
        bool isGrazingHit)
    {
        var invData = action.invData;
        if (IsHitValid(invData, hitInfo, out _))
            if (ExecuteDensityHoe(invData, hitInfo, action.indexInEntityOfAction)) return;
        base.hitTarget(action, hitInfo, isGrazingHit);
    }

    public override RenderCubeType GetFocusType(ItemActionData action) =>
        IsHitValid(action) ? RenderCubeType.FaceTop : base.GetFocusType(action);

    public override ItemClass.EnumCrosshairType GetCrosshairType(ItemActionData action) =>
        IsHitValid(action) ? ItemClass.EnumCrosshairType.Plus : base.GetCrosshairType(action);

    public override bool isShowOverlay(ItemActionData action) =>
        IsHitValid(action) || base.isShowOverlay(action);

    public override void getOverlayData(
        ItemActionData action,
        out float _perc,
        out string _text)
    {
        if (IsHitValid(action, out sbyte density))
        {
            _text = Localization.Get(IsPlayerCrouching(action.invData)
                ? "ttDensityHoeActionCrouched" : "ttDensityHoeAction");
            if (density < 0) _perc = density / -128f; // sbyte.MinValue
            else if (density > 0) _perc = density / 127f; // sbyte.MaxValue
            else _perc = 0f;
            return;
        }
        base.getOverlayData(action, out _perc, out _text);
    }

    private static bool IsPlayerCrouching(ItemInventoryData invData)
    {
        var player = invData.holdingEntity as EntityPlayerLocal;
        return (bool)player?.vp_FPController?.Player?.Crouch.Active;
    }

    private static bool IsShiftPressed =>
        Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

    // Execute the level averaging/filling action
    // Return `true` if action was executed
    private bool ExecuteDensityHoe(
        ItemInventoryData invData,
        WorldRayHitInfo hitInfo,
        int actionIndex)
    {
        Vector3i position = hitInfo.hit.blockPos;
        bool reduceDensity = ActionType == DensityAction.FillDensity &&
            IsShiftPressed;
        List<BlockChangeInfo> changes = BuildDensityChanges(
            invData.world, invData.holdingEntity, position, reduceDensity);
        if (changes.Count == 0) return true;

        if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
        {
            invData.world.SetBlocksRPC(changes);
        }
        else
        {
            NetPackageOcbDensityHoe request =
                NetPackageManager.GetPackage<NetPackageOcbDensityHoe>()
                    .Setup(invData.holdingEntity.entityId, actionIndex,
                        position, reduceDensity);
            SingletonMonoBehaviour<ConnectionManager>.Instance.SendToServer(request);
        }

        if (!string.IsNullOrEmpty(SoundHoe))
            invData.holdingEntity.PlayOneShot(SoundHoe);

        return true;
    }

    private List<BlockChangeInfo> BuildDensityChanges(
        World world, EntityAlive holdingEntity, Vector3i position,
        bool reduceDensity)
    {
        List<BlockChangeInfo> changes = new List<BlockChangeInfo>();
        BlockValue BV = world.GetBlock(position);

        if (ActionType == DensityAction.LevelAray)
        {
            changes.Add(new BlockChangeInfo(new BlockValueRef(position), BV,
                world.GetDensity(position.x, position.y, position.z)));
        }

        GatherNeighbours(world, position + Vector3i.forward, ref changes,
            ActionType == DensityAction.FillDensity);
        GatherNeighbours(world, position + Vector3i.right, ref changes,
            ActionType == DensityAction.FillDensity);
        GatherNeighbours(world, position + Vector3i.back, ref changes,
            ActionType == DensityAction.FillDensity);
        GatherNeighbours(world, position + Vector3i.left, ref changes,
            ActionType == DensityAction.FillDensity);

        if (holdingEntity.IsCrouching)
        {
            GatherNeighbours(world, position + Vector3i.forward + Vector3i.right,
                ref changes, ActionType == DensityAction.FillDensity);
            GatherNeighbours(world, position + Vector3i.back + Vector3i.right,
                ref changes, ActionType == DensityAction.FillDensity);
            GatherNeighbours(world, position + Vector3i.back + Vector3i.left,
                ref changes, ActionType == DensityAction.FillDensity);
            GatherNeighbours(world, position + Vector3i.forward + Vector3i.left,
                ref changes, ActionType == DensityAction.FillDensity);
        }

        if (ActionType == DensityAction.LevelAray)
        {
            int sum = 0;
            foreach (var change in changes)
                sum += change.density;
            float avg = sum / (float)changes.Count;
            foreach (var change in changes)
            {
                change.density = (sbyte)(0.35f * avg
                    + 0.65f * change.density);
                sum -= change.density;
            }
            int density = changes[0].density + sum;
            if (density < sbyte.MinValue) changes[0].density = sbyte.MinValue;
            else if (density > sbyte.MaxValue) changes[0].density = sbyte.MaxValue;
            else changes[0].density = (sbyte)density;
        }

        if (ActionType == DensityAction.FillDensity)
        {
            if (reduceDensity)
            {
                foreach (var change in changes)
                    if (change.density < 0)
                        change.density = (sbyte)((change.density - 1) / 2);
            }
            else
            {
                foreach (var change in changes)
                {
                    // Do not fill up fully to leave top sticking out
                    change.density = (sbyte)((change.density - 55) / 2);
                }
            }
        }

        for (int i = changes.Count - 1; i >= 0; i--)
        {
            BlockChangeInfo change = changes[i];
            if (!change.blockValueRef.TryGetBlockPos(out Vector3i changePosition) ||
                world.GetDensity(changePosition.x, changePosition.y, changePosition.z)
                    == change.density)
                changes.RemoveAt(i);
        }

        return changes;
    }

    public void ApplyServerRequest(
        World world,
        GameManager gameManager,
        EntityPlayer player,
        int actionIndex,
        Vector3i position,
        bool reduceDensity,
        PlatformUserIdentifierAbs persistentPlayerId)
    {
        if (world == null || world.ChunkCache == null || gameManager == null ||
            player == null || player.inventory == null || actionIndex < 0)
            return;

        ItemClass heldItem = player.inventory.holdingItem;
        ItemInventoryData invData = player.inventory.holdingItemData;
        if (heldItem == null || heldItem.Actions == null || invData == null ||
            actionIndex >= heldItem.Actions.Length ||
            !(heldItem.Actions[actionIndex] is ItemActionDensityHoe) ||
            actionIndex >= invData.actionData.Count)
            return;

        ItemActionDensityHoe action = heldItem.Actions[actionIndex]
            as ItemActionDensityHoe;
        ItemActionData actionData = invData.actionData[actionIndex];
        if (!(actionData is ItemActionDynamicMelee.ItemActionDynamicMeleeData meleeData) ||
            !meleeData.Attacking || meleeData.HasReleased ||
            Time.time - meleeData.lastUseTime > meleeData.attackTime + 0.5f ||
            !player.IsAttackValid() ||
            actionData.invData != invData ||
            actionData.indexInEntityOfAction != actionIndex ||
            !action.IsServerTargetValid(invData, actionData, position))
            return;

        long attackKey = ((long)player.entityId << 32) | (uint)actionIndex;
        lock (AppliedAttackTimes)
        {
            if (AppliedAttackTimes.TryGetValue(attackKey, out float appliedTime) &&
                appliedTime == meleeData.lastUseTime)
                return;
            AppliedAttackTimes[attackKey] = meleeData.lastUseTime;
        }

        List<BlockChangeInfo> changes = action.BuildDensityChanges(
            world, player, position, reduceDensity);
        if (changes.Count > 0)
            gameManager.SetBlocksRPC(changes, persistentPlayerId);
    }

    private bool IsServerTargetValid(
        ItemInventoryData invData,
        ItemActionData actionData,
        Vector3i position)
    {
        WorldRayHitInfo serverHit = GetExecuteActionTarget(actionData);
        return serverHit != null &&
            IsHitValid(invData, serverHit, out _) &&
            serverHit.hit.blockPos.Equals(position);
    }

    private void GatherNeighbours(World world,
        Vector3i position,
        ref List<BlockChangeInfo> changes,
        bool isFillAction)
    {
        BlockValue BV = world.GetBlock(position);
        if (BV.isair || BV.isWater) return;
        bool isTerrain = BV.Block.shape.IsTerrain();
        // Fill action will ignore all terrains
        if (isFillAction && isTerrain) return;
        // Level action will ignore non-terrains
        if (!isFillAction && !isTerrain) return;
        // Check if block supports terrain leveling
        if (!IsDensitySupported(BV.Block)) return;
        sbyte density = world.GetDensity(position.x, position.y, position.z);
        // density = (sbyte)((density + MarchingCubes.DensityTerrainHi) / 2);
        // if (isFillAction && world.GetDensity(position.x, position.y, position.z) < density) return;
        changes.Add(new BlockChangeInfo(new BlockValueRef(position), BV, density));
    }

    private static bool IsDensitySupported(Block block)
    {
        if (block.shape.IsSolidCube) return true;
        string name = block.GetBlockName();
        string shape = block.GetAutoShapeShapeName();
        // Log.Out(" Check Block {0} ({1})", name, shape);
        if (shape != null && shape.StartsWith("cube")) return true;
        return name != null && (name.StartsWith("farmPlotBlock") ||
            name.EqualsCaseInsensitive("glassBusinessBlock") ||
            block.Properties.GetBool("DensitySupport")) /* ||
            block.blockMaterial.FertileLevel > 15 */;
    }

    private bool IsHitValid(
        ItemInventoryData invData,
        WorldRayHitInfo hitInfo,
        out sbyte density)
    {
        density = MarchingCubes.DensityAir;
        // Check for overall hit validity
        if (!hitInfo.bHitValid) return false;
        // Only works for terrain and blocks (with density)
        if (!GameUtils.IsBlockOrTerrain(hitInfo.tag)) return false;
        // Get additional info from structs
        Vector3i pos = hitInfo.hit.blockPos;
        BlockValue BV = hitInfo.hit.blockValue;
        // Allow action for blocks with density and for all terrain
        density = invData.world.GetDensity(pos.x, pos.y, pos.z);
        if (density >= 0 || !BV.Block.shape.IsTerrain()) return false;
        // Check below will allow spreading density over blocks
        // Note: disabled since cheasy and doesn't always work
        // if (density > MarchingCubes.DensityTerrainHi &&
        //     !BV.Block.shape.IsTerrain()) return false;
        // Check distance for this hit to be within our range
        return hitInfo.hit.distanceSq <= BlockRange * BlockRange;
    }

    private bool IsHitValid(ItemActionData action, out sbyte density)
        => IsHitValid(action.invData, action.GetUpdatedHitInfo(), out density);

    private bool IsHitValid(ItemActionData action)
        => IsHitValid(action, out sbyte _);
}

[Preserve]
public class NetPackageOcbDensityHoe : NetPackage
{
    private int entityId;
    private int actionIndex;
    private Vector3i blockPosition;
    private bool reduceDensity;

    public override NetPackageDirection PackageDirection =>
        NetPackageDirection.ToServer;

    public NetPackageOcbDensityHoe Setup(
        int _entityId, int _actionIndex, Vector3i _blockPosition,
        bool _reduceDensity)
    {
        entityId = _entityId;
        actionIndex = _actionIndex;
        blockPosition = _blockPosition;
        reduceDensity = _reduceDensity;
        return this;
    }

    public override void read(PooledBinaryReader reader)
    {
        entityId = reader.ReadInt32();
        actionIndex = reader.ReadInt32();
        blockPosition = new Vector3i(
            reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
        reduceDensity = reader.ReadBoolean();
    }

    public override void write(PooledBinaryWriter writer)
    {
        base.write(writer);
        ((System.IO.BinaryWriter)writer).Write(entityId);
        ((System.IO.BinaryWriter)writer).Write(actionIndex);
        ((System.IO.BinaryWriter)writer).Write(blockPosition.x);
        ((System.IO.BinaryWriter)writer).Write(blockPosition.y);
        ((System.IO.BinaryWriter)writer).Write(blockPosition.z);
        ((System.IO.BinaryWriter)writer).Write(reduceDensity);
    }

    public override void ProcessPackage(World world, GameManager callbacks)
    {
        if (!SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer ||
            Sender == null || !ValidEntityIdForSender(entityId) ||
            world == null || world.ChunkCache == null || callbacks == null)
            return;

        EntityPlayer player = world.GetEntity(entityId) as EntityPlayer;
        if (player == null || player.inventory == null || Sender.PlatformId == null)
            return;

        ItemClass heldItem = player.inventory.holdingItem;
        if (heldItem == null || heldItem.Actions == null || actionIndex < 0 ||
            actionIndex >= heldItem.Actions.Length ||
            !(heldItem.Actions[actionIndex] is ItemActionDensityHoe action))
            return;

        action.ApplyServerRequest(world, callbacks, player, actionIndex,
            blockPosition, reduceDensity, Sender.PlatformId);
    }
}
