namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

public static class OperatorQueueReferences
{
    public static IReadOnlyList<Channel> Unlink(IEnumerable<Channel> channels, Guid queueId)
    {
        var changed = new List<Channel>();
        foreach (var channel in channels)
        {
            if (channel.DefaultQueueId != queueId)
            {
                continue;
            }

            channel.Update(
                channel.Name,
                channel.OwningTeamId,
                null,
                channel.BotId,
                channel.DisplayName,
                channel.Signature,
                channel.IsEnabled);
            changed.Add(channel);
        }

        return changed;
    }
}
