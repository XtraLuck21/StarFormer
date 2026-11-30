using UnityEditor;

// Local preparation only: validates current Gold scenes, refreshes maps and exports WebGL.
public static class GoldReleaseBuild
{
    private static readonly string[] ExpectedScenes = {
        "Navigation", "IntroBox", "IntroBubble", "IntroBouncyBall",
        "Level01", "IntroSpider", "IntroFan", "Level02",
        "Level03-fire-rope", "Level03-water", "Level03-carrier", "Level03-UCLA"
    };

    [MenuItem("Build/Prepare Gold WebGL")]
    public static void Build()
    {
        BetaReleaseBuild.ExportMapsAndVerify(ExpectedScenes, "Logs/GoldReleaseSceneVerification.json");
        WebGLBuild.Build();
    }
}
