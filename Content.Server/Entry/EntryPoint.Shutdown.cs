using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Robust.Shared.Network;

namespace Content.Server.Entry;

public sealed partial class EntryPoint
{
    [Dependency] private IServerNetManager _shutdownNetwork = default!;

    public override void Shutdown()
    {
        base.Shutdown();

        if (!_shutdownNetwork.IsRunning || _shutdownNetwork.ChannelCount == 0)
            return;

        var log = _log.GetSawmill("server.shutdown");
        var count = _shutdownNetwork.ChannelCount;
        var started = Stopwatch.GetTimestamp();
        try
        {
            var reason = _updateManager.ShutdownReason;
            if (string.IsNullOrWhiteSpace(reason))
                reason = Loc.GetString("ws-server-disconnecting");

            if (!DrainConnections(_shutdownNetwork, reason, TimeSpan.FromSeconds(5)))
                log.Warning($"Disconnect timed out with {_shutdownNetwork.ChannelCount} channels remaining.");
            else
                log.Info($"Closed {count} channels before transport shutdown in {Stopwatch.GetElapsedTime(started).TotalMilliseconds:F0} ms.");
        }
        catch (Exception e)
        {
            // A failing disconnect callback must not prevent the engine's cleanup.
            log.Error($"Failed to finish disconnecting clients before transport shutdown: {e}");
        }
    }

    // Lidgren's final peer heartbeat can process pending ACKs after resetting the
    // send windows. Let normal connection heartbeats remove the channels first.
    internal static bool DrainConnections(IServerNetManager network, string reason, TimeSpan timeout)
    {
        var message = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            [NetDisconnectMessage.ReasonKey] = reason,
            [NetDisconnectMessage.RedialKey] = true,
        });

        var started = Stopwatch.GetTimestamp();
        // Session teardown broadcasts to the remaining players. Keep those
        // channels usable until the previous disconnect has been processed.
        while (network.Channels.FirstOrDefault() is { } channel)
        {
            channel.Disconnect(message);

            // Disconnecting already clears IsConnected. Wait for removal on
            // Disconnected instead, with one shared deadline for all clients.
            while (network.Channels.Contains(channel))
            {
                if (Stopwatch.GetElapsedTime(started) >= timeout)
                    return false;

                network.ProcessPackets();
                if (network.Channels.Contains(channel))
                    Thread.Sleep(1);
            }
        }

        return true;
    }
}
