using System;
using Wordys.Core;

/// <summary>
/// One rewarded ad with the usual bookkeeping: the interstitial cool-down starts, the save is written at
/// once (the reward must survive the app being closed right after) and analytics records the kind.
/// done(true) only when the ad was watched to the end.
/// </summary>
public static class RewardedAds
{
    public static bool Ready => Services.Ads != null && Services.Ads.RewardedReady;

    public static void Watch(string kind, Action<bool> done)
    {
        if (!Ready)
        {
            Effects.Toast(L.AdUnavailableMessage);
            done?.Invoke(false);
            return;
        }
        Services.Ads.ShowRewarded(earned =>
        {
            if (earned)
            {
                var save = SaveStore.Instance;
                AdPolicy.OnRewardedWatched(save.Data.Ads, Services.Now);
                Services.Analytics?.Log("ad_rewarded", ("kind", kind));
            }
            done?.Invoke(earned);
            if (earned)
            {
                SaveStore.Instance.MarkDirty();
                SaveStore.Instance.Save(flushToDisk: true);
            }
        });
    }
}
