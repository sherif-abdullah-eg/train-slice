using System;
using UnityEngine;

// One plot of the farm: a square of tilled soil holding one crop at a time.
//
// The state is a timestamp, not a countdown, because the timer has to survive the app being closed:
// a crop planted at nine is ready at half past nine whether the game was open or not. That is the
// spine of a Happy Farm style game - he plants, leaves, and comes back to something grown.
public class FarmPlot : MonoBehaviour
{
    public int index;
    public Transform crop;          // the plant cards, scaled by how far the crop has come
    public Renderer marker;         // the bright tag that says "ready to harvest"
    public int growSeconds = 90;
    public int yieldPerHarvest = 5;

    public const int Empty = 0, Growing = 1, Ready = 2;
    public int state = Empty;

    long plantedTicks;

    public float Progress(long nowTicks)
    {
        if (state == Empty) return 0f;
        if (state == Ready) return 1f;
        double seconds = (nowTicks - plantedTicks) / (double)TimeSpan.TicksPerSecond;
        return Mathf.Clamp01((float)(seconds / Mathf.Max(1, growSeconds)));
    }

    public int SecondsLeft(long nowTicks)
    {
        if (state != Growing) return 0;
        double seconds = (nowTicks - plantedTicks) / (double)TimeSpan.TicksPerSecond;
        return Mathf.Max(0, Mathf.CeilToInt((float)(growSeconds - seconds)));
    }

    public void Plant(long nowTicks, int secondsAgo)
    {
        state = Growing;
        plantedTicks = nowTicks - (long)secondsAgo * TimeSpan.TicksPerSecond;
        Refresh(nowTicks);
    }

    public void Refresh(long nowTicks)
    {
        if (state == Growing && Progress(nowTicks) >= 1f) state = Ready;
        float p = state == Empty ? 0f : Progress(nowTicks);
        if (crop != null)
        {
            crop.gameObject.SetActive(state != Empty);
            // A crop comes up as shoots and fills the plot: narrow and low at the start, a full stand
            // at the end. The change in height is what tells him at a glance how far along it is.
            crop.localScale = new Vector3(Mathf.Lerp(0.38f, 1f, p), Mathf.Lerp(0.10f, 1f, p), Mathf.Lerp(0.38f, 1f, p));
        }
        if (marker != null) marker.gameObject.SetActive(state == Ready);
    }

    public int Harvest()
    {
        if (state != Ready) return 0;
        state = Empty;
        return yieldPerHarvest;
    }

    public void LoadState(int savedState, long ticks)
    {
        state = savedState;
        plantedTicks = ticks;
        Refresh(DateTime.UtcNow.Ticks);
    }

    public long PlantedTicks { get { return plantedTicks; } }
}
