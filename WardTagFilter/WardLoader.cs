using System;
using System.Collections.Generic;
using System.Linq;

namespace WardTagFilter;

/// <summary>
/// Steps through wards one at a time after the user presses the load button. Each ward is only requested once the
/// previous one has arrived (or timed out) and a pause has passed, and everything stops when the ward menu closes.
/// </summary>
public sealed class WardLoader(Func<bool> isMenuReady, Action<int> selectWard)
{
    public static readonly TimeSpan Pause = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(6);
    private const int MaxTimeoutsInARow = 2;

    private readonly Queue<int> queue = new();
    private int? waitingFor;
    private DateTime deadline;
    private DateTime nextRequest;
    private int timeoutsInARow;
    private int lastWard;
    private int skipped;

    private DistrictKey? lastDistrict;

    /// <summary>The district of the open ward menu. Null while it is closed or its first ward has not arrived.</summary>
    /// <remarks>Checks the menu itself, because a ward can still arrive just after the menu closes.</remarks>
    public DistrictKey? MenuDistrict => isMenuReady() ? lastDistrict : null;

    public bool IsRunning { get; private set; }

    public int Done { get; private set; }

    public int Total { get; private set; }

    /// <summary>Why the last run ended, if the user should know.</summary>
    public string? Message { get; private set; }

    public void Start(IEnumerable<int> wards, DateTime now)
    {
        if (IsRunning || MenuDistrict == null)
            return;

        queue.Clear();
        // The game may not send the ward that is already on screen again, so select another one first.
        foreach (var ward in wards.OrderBy(w => w == lastWard).ThenBy(w => w))
            queue.Enqueue(ward);

        Total = queue.Count;
        Done = 0;
        skipped = 0;
        timeoutsInARow = 0;
        waitingFor = null;
        nextRequest = now;
        Message = null;
        IsRunning = Total > 0;
    }

    public void Stop(string? message = null)
    {
        IsRunning = false;
        waitingFor = null;
        queue.Clear();
        Message = message;
    }

    public void OnWardReceived(DistrictKey district, int ward, DateTime now)
    {
        if (IsRunning && lastDistrict != district)
            Stop("Stopped: the ward menu changed to another district.");

        lastDistrict = district;
        lastWard = ward;

        if (!IsRunning || waitingFor != ward)
            return;

        timeoutsInARow = 0;
        Advance(now);
    }

    public void OnMenuClosed()
    {
        lastDistrict = null;
        if (IsRunning)
            Stop("Stopped: the ward menu was closed.");
    }

    /// <summary>Call every frame.</summary>
    public void Tick(DateTime now)
    {
        if (!IsRunning)
            return;

        if (waitingFor != null)
        {
            if (now < deadline)
                return;

            skipped++;
            if (++timeoutsInARow >= MaxTimeoutsInARow)
            {
                Stop("Stopped: the game is not answering. Try again in a moment.");
                return;
            }

            Advance(now);
        }

        if (!IsRunning || now < nextRequest)
            return;

        if (!isMenuReady())
        {
            Stop("Stopped: the ward menu is not available.");
            return;
        }

        var ward = queue.Dequeue();
        waitingFor = ward;
        deadline = now + Timeout;
        selectWard(ward);
    }

    private void Advance(DateTime now)
    {
        waitingFor = null;
        Done++;
        nextRequest = now + Pause;
        if (queue.Count == 0)
            Stop(skipped > 0 ? $"Finished, but {skipped} ward(s) did not load." : null);
    }
}
