using System.IO;

// A minimal scene, for when the full one will not finish.
//
// The full scene build and its twenty captures have passed twenty minutes in the CI runner three
// times in a row, and the frames that matter most are two close shots of the locomotive's nose. This
// switch builds a scene with only what those two shots need - ground, a length of track, the
// locomotive, the night, the camera - and renders only those two frames.
//
// It is a file, not an environment variable, so switching it on is a commit and switching it off is
// another one, with nothing to configure in the workflow.
public static class MinimalRun
{
    const string Flag = "Assets/Editor/minimal.flag";

    public static bool On
    {
        get { return File.Exists(Flag); }
    }
}
