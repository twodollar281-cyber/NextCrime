using UnityEngine;

namespace NextCrime.Story
{
    /// <summary>Attaches the custom skinned humanoid rig to the active campaign lead.</summary>
    [DisallowMultipleComponent]
    public sealed class StoryProtagonistVisual : MonoBehaviour
    {
        private bool built;
        public void Build()
        {
            if (built) return;
            built = true;
            var importedSkin=GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(importedSkin.Length>0)
            {
                var animationDriver=GetComponent<NextCrimeCharacterAnimationDriver>();
                if(animationDriver==null)animationDriver=gameObject.AddComponent<NextCrimeCharacterAnimationDriver>();
                animationDriver.Initialize();
                return;
            }
            var rootRenderer = GetComponent<Renderer>();
            if (rootRenderer != null) rootRenderer.enabled = false;
            var rig = GetComponent<NextCrimeHumanoidRig>();
            if (rig == null) rig = gameObject.AddComponent<NextCrimeHumanoidRig>();
            rig.Build(gameObject.name);
        }

        private void Start() { Build(); }
    }
}