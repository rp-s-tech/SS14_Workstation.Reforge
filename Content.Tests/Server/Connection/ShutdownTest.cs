using System;
using System.Collections.Generic;
using System.Text.Json;
using Content.Server.Entry;
using Moq;
using NUnit.Framework;
using Robust.Shared.Network;

namespace Content.Tests.Server.Connection;

[TestFixture]
public sealed class ShutdownTest
{
    [Test]
    public void DrainsActiveAndLateChannelsBeforeReturning()
    {
        const string reason = "Перезапуск \"станции\"";
        var network = new Mock<IServerNetManager>();
        var first = new Mock<INetChannel>();
        var second = new Mock<INetChannel>();
        var late = new Mock<INetChannel>();
        var channels = new List<INetChannel> { first.Object, second.Object };
        network.SetupGet(n => n.Channels).Returns(channels);
        network.Setup(n => n.ProcessPackets()).Callback(() =>
        {
            if (channels.Remove(first.Object))
            {
                second.Verify(c => c.Disconnect(It.IsAny<string>()), Times.Never);
                channels.Add(late.Object);
            }
            else
                channels.RemoveAt(0);
        });

        Assert.That(EntryPoint.DrainConnections(network.Object, reason, TimeSpan.FromSeconds(5)), Is.True);
        network.Verify(n => n.ProcessPackets(), Times.Exactly(3));
        foreach (var channel in new[] { first, second, late })
        {
            channel.Verify(c => c.Disconnect(It.IsAny<string>()), Times.Once);
            using var json = JsonDocument.Parse((string) channel.Invocations[0].Arguments[0]);
            Assert.That(json.RootElement.GetProperty(NetDisconnectMessage.ReasonKey).GetString(), Is.EqualTo(reason));
            Assert.That(json.RootElement.GetProperty(NetDisconnectMessage.RedialKey).GetBoolean(), Is.True);
        }
    }

    [Test]
    public void StalledChannelDoesNotBlockShutdown()
    {
        var network = new Mock<IServerNetManager>();
        var channel = new Mock<INetChannel>();
        network.SetupGet(n => n.Channels).Returns(new[] { channel.Object });

        Assert.That(EntryPoint.DrainConnections(network.Object, "Shutdown", TimeSpan.Zero), Is.False);
        channel.Verify(c => c.Disconnect(It.IsAny<string>()), Times.Once);
        network.Verify(n => n.ProcessPackets(), Times.Never);
    }
}
