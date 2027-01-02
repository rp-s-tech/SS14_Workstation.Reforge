using Content.Shared.Atmos.Components;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared.Atmos.Consoles;

public abstract class SharedAtmosMonitoringConsoleSystem : EntitySystem
{
    public static bool TryGetDevice(AtmosMonitoringConsoleComponent console, NetEntity id, out AtmosDeviceNavMapData device) =>
        console.AtmosDevices.TryGetValue(id, out device);

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<AtmosMonitoringConsoleComponent, ComponentGetState>(OnGetState);
    }

    private void OnGetState(EntityUid uid, AtmosMonitoringConsoleComponent component, ref ComponentGetState args)
    {
        var full = args.FromTick <= component.CreationTick || args.FromTick <= component.ForceFullUpdateTick;
        var chunks = new Dictionary<Vector2i, Dictionary<AtmosMonitoringConsoleSubnet, ulong>>(
            full ? component.AtmosPipeChunks.Count : 0);

        foreach (var (origin, chunk) in component.AtmosPipeChunks)
        {
            if (!full && chunk.LastUpdate < args.FromTick)
                continue;

            // Pipe and device dictionaries are mutated in place after this snapshot.
            chunks.Add(origin, new(chunk.AtmosPipeData));
        }

        args.State = full
            ? new AtmosMonitoringConsoleState(chunks, new(component.AtmosDevices))
            : new AtmosMonitoringConsoleDeltaState(chunks, new(component.AtmosDevices), new(component.AtmosPipeChunks.Keys));
    }

    #region: System messages

    [Serializable, NetSerializable]
    protected sealed class AtmosMonitoringConsoleState(
        Dictionary<Vector2i, Dictionary<AtmosMonitoringConsoleSubnet, ulong>> chunks,
        Dictionary<NetEntity, AtmosDeviceNavMapData> atmosDevices)
        : ComponentState
    {
        public Dictionary<Vector2i, Dictionary<AtmosMonitoringConsoleSubnet, ulong>> Chunks = chunks;
        public Dictionary<NetEntity, AtmosDeviceNavMapData> AtmosDevices = atmosDevices;
    }

    [Serializable, NetSerializable]
    protected sealed class AtmosMonitoringConsoleDeltaState(
        Dictionary<Vector2i, Dictionary<AtmosMonitoringConsoleSubnet, ulong>> modifiedChunks,
        Dictionary<NetEntity, AtmosDeviceNavMapData> atmosDevices,
        HashSet<Vector2i> allChunks)
        : ComponentState, IComponentDeltaState<AtmosMonitoringConsoleState>
    {
        public Dictionary<Vector2i, Dictionary<AtmosMonitoringConsoleSubnet, ulong>> ModifiedChunks = modifiedChunks;
        public Dictionary<NetEntity, AtmosDeviceNavMapData> AtmosDevices = atmosDevices;
        public HashSet<Vector2i> AllChunks = allChunks;

        public void ApplyToFullState(AtmosMonitoringConsoleState state)
        {
            foreach (var key in state.Chunks.Keys)
            {
                if (!AllChunks.Contains(key))
                    state.Chunks.Remove(key);
            }

            foreach (var (index, data) in ModifiedChunks)
            {
                state.Chunks[index] = new Dictionary<AtmosMonitoringConsoleSubnet, ulong>(data);
            }

            state.AtmosDevices.Clear();
            foreach (var (nuid, atmosDevice) in AtmosDevices)
            {
                state.AtmosDevices.Add(nuid, atmosDevice);
            }
        }

        public AtmosMonitoringConsoleState CreateNewFullState(AtmosMonitoringConsoleState state)
        {
            var chunks = new Dictionary<Vector2i, Dictionary<AtmosMonitoringConsoleSubnet, ulong>>(AllChunks.Count);

            // The new network may extend beyond every chunk in the previous snapshot.
            foreach (var index in AllChunks)
            {
                if (ModifiedChunks.TryGetValue(index, out var data) || state.Chunks.TryGetValue(index, out data))
                    chunks.Add(index, new(data));
            }

            return new AtmosMonitoringConsoleState(chunks, new(AtmosDevices));
        }
    }

    #endregion
}
