using UnityEditor;
using UnityEngine;

// Local analytics release preparation. Never publishes or changes scene assets.
public static class AnalyticsGoldBuild
{
    public static void Build()
    {
        string originalVersion = PlayerSettings.bundleVersion;
        try
        {
            var settings = Resources.Load<AnalyticsSettings>("AnalyticsSettings");
            PlayerSettings.bundleVersion = settings.BuildVersion;
            AnalyticsVerification.VerifyLevel3ConfigurationBatch();
            GoldReleaseBuild.Build();
        }
        finally { PlayerSettings.bundleVersion = originalVersion; }
    }
}
