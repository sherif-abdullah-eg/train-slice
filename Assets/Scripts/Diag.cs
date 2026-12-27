using UnityEngine;

// The last thing that went wrong, kept where a screenshot can show it.
//
// The phone has no console I can read. So when a fault happens the game writes the message to
// the screen and to a file in the app's own storage: the next report from the device carries the
// actual error instead of a description of the symptom.
public static class Diag
{
    public static string Last = "";
    static bool written;

    public static void Fault(string where, System.Exception e)
    {
        Last = where + ": " + e.GetType().Name + " " + e.Message;
        Debug.LogError("[DIAG] " + Last + "\n" + e.StackTrace);
        Write();
    }

    public static void Note(string text)
    {
        Last = text;
        Debug.Log("[DIAG] " + text);
        Write();
    }

    static void Write()
    {
        try
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "diag.txt"), Last);
            written = true;
        }
        catch { if (!written) written = true; }
    }
}
