using UnityEngine;

public class StepVisualController : MonoBehaviour
{
    [Header("Spawn Settings")]
    public Transform spawnPoint;

    GameObject currentInstance;

    public void ShowStepVisual(GameObject glbPrefab, string animationName)
    {
        Clear();

        if (glbPrefab == null)
        {
            Debug.LogWarning("No GLB prefab for this step");
            return;
        }

        currentInstance = Instantiate(glbPrefab, spawnPoint.position, spawnPoint.rotation);

        // Prefer Mecanim Animator
        var animator = currentInstance.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            if (!string.IsNullOrEmpty(animationName))
            {
                animator.Play(animationName, 0, 0f);
            }
            return;
        }

        // Fallback: legacy Animation component (some GLB imports use this)
        var legacy = currentInstance.GetComponentInChildren<Animation>();
        if (legacy != null)
        {
            if (!string.IsNullOrEmpty(animationName) && legacy.GetClip(animationName) != null)
            {
                legacy.Play(animationName);
            }
            else
            {
                // Play the first available clip if no name matched
                foreach (AnimationState state in legacy)
                {
                    legacy.Play(state.name);
                    break;
                }
            }

            return;
        }

        Debug.LogError(
            "No Animator or Animation component found on spawned GLB model. " +
            "Ensure the prefab contains an Animator with clips or an Animation component. Prefab: " + glbPrefab.name
        );
    }

    public void Clear()
    {
        if (currentInstance != null)
        {
            Destroy(currentInstance);
            currentInstance = null;
        }
    }
}
