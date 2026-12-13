namespace DevHangar.Core.Updates;

/// <param name="CheckEnabled">Look for a newer image now and then and tell the user. Never changes anything.</param>
/// <param name="AutoUpdateEnabled">Also install it without asking, inside the window. Off by default.</param>
/// <param name="WindowStartHour">Local hour (0-23) the automatic update window opens.</param>
/// <param name="WindowEndHour">Local hour (0-23) it closes. Equal to the start means any time. May be earlier than the start to cross midnight.</param>
public record UpdateSettings(bool CheckEnabled, bool AutoUpdateEnabled, int WindowStartHour, int WindowEndHour)
{
    public static readonly UpdateSettings Default = new(CheckEnabled: true, AutoUpdateEnabled: false, WindowStartHour: 2, WindowEndHour: 5);

    public bool IsInWindow(int hour)
    {
        if (WindowStartHour == WindowEndHour)
        {
            return true;
        }

        if (WindowStartHour < WindowEndHour)
        {
            return hour >= WindowStartHour && hour < WindowEndHour;
        }

        return hour >= WindowStartHour || hour < WindowEndHour;
    }
}
