using System;

namespace WardTagFilter;

/// <summary>
/// Takes the player to a plot after they choose it. The character cannot teleport while the ward menu is open, so this
/// closes it first and hands over to the travel plugin once the character is free.
/// </summary>
/// <param name="closeMenus">Closes one open aetheryte menu, if there is one.</param>
public sealed class PlotTravel(ITravelPlugin plugin, Func<bool> isPlayerFree, Action closeMenus)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan CloseInterval = TimeSpan.FromMilliseconds(500);

    private (DistrictKey District, Plot Plot)? waiting;
    private bool travelling;
    private DateTime deadline;
    private DateTime nextClose;

    public bool IsActive => waiting != null || travelling;

    public string Destination { get; private set; } = string.Empty;

    /// <summary>Why the last trip did not start or ended early, if the user should know.</summary>
    public string? Message { get; private set; }

    /// <summary>Why a trip cannot start now, or null if it can.</summary>
    public string? Problem(DistrictKey district)
    {
        if (IsActive)
            return "Already going to a plot.";
        if (!plugin.IsLoaded)
            return "This needs the Lifestream plugin.";
        if (Lifestream.City(district.TerritoryId) == null)
            return "Lifestream does not know this district.";
        try
        {
            return plugin.IsBusy() ? "Lifestream is busy." : null;
        }
        catch (Exception)
        {
            return "Lifestream is not answering.";
        }
    }

    public void Start(DistrictKey district, Plot plot, DateTime now)
    {
        Message = Problem(district);
        if (Message != null)
            return;

        waiting = (district, plot);
        Destination = $"ward {plot.Ward}, plot {plot.Number}";
        deadline = now + Timeout;
        nextClose = now;
    }

    public void Stop()
    {
        var abort = travelling;
        End(null);
        if (!abort)
            return;

        try
        {
            plugin.Abort();
        }
        catch (Exception)
        {
            Message = "Could not reach Lifestream to stop it.";
        }
    }

    /// <summary>Call every frame.</summary>
    public void Tick(DateTime now)
    {
        try
        {
            if (travelling)
            {
                if (!plugin.IsBusy())
                    End(null);
            }
            else if (waiting is { } target)
            {
                Wait(target.District, target.Plot, now);
            }
        }
        catch (Exception)
        {
            End("Stopped: Lifestream is not answering.");
        }
    }

    private void Wait(DistrictKey district, Plot plot, DateTime now)
    {
        if (isPlayerFree())
        {
            // Something else may have started it in the meantime.
            if (plugin.IsBusy())
            {
                End("Lifestream is busy.");
                return;
            }

            waiting = null;
            travelling = true;
            plugin.GoTo(district, plot);
        }
        else if (now >= deadline)
        {
            End("Your character is busy. Close any open menus and try again.");
        }
        else if (now >= nextClose)
        {
            nextClose = now + CloseInterval;
            closeMenus();
        }
    }

    private void End(string? message)
    {
        waiting = null;
        travelling = false;
        Message = message;
    }
}
