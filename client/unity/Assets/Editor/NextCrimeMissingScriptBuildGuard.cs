using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NextCrime.Editor
{
    /// <summary>
    /// Stops Android builds from silently shipping scenes containing missing MonoBehaviour
    /// references. Unity's console warning is otherwise non-fatal and can leave gameplay
    /// objects (players, NPCs, vehicles and mission markers) without required behaviour.
    /// </summary>
    public sealed class NextCrimeMissingScriptBuildGuard : IProcessSceneWithReport
    {
        public int callbackOrder => 10000;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || report.summary.platform != BuildTarget.Android || !scene.IsValid())
                return;

            var missing = new List<string>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    var components = transform.gameObject.GetComponents<Component>();
                    int count = components.Count(component => component == null);
                    if (count > 0)
                        missing.Add(transform.gameObject.name + " (" + count + ")");
                }
            }

            if (missing.Count == 0)
                return;

            const int maxNames = 30;
            string details = string.Join("\n", missing.Take(maxNames).Select(name => " - " + name));
            if (missing.Count > maxNames)
                details += "\n - ... and " + (missing.Count - maxNames) + " more object(s)";

            throw new BuildFailedException(
                "NEXTCRIME_MISSING_MONOBEHAVIOURS: scene '" + scene.path + "' contains " +
                missing.Sum(entry => 1) + " GameObject(s) with missing script components. " +
                "Restore the original script GUID/reference or repair the source asset before release.\n" +
                details);
        }
    }
}
