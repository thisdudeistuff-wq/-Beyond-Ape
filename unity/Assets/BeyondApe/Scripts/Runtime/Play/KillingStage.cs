using UnityEngine;

namespace BeyondApe
{
    /// <summary>Runs the takedowns between the moment everybody's place is known and the moment their bodies are drawn.</summary>
    [DefaultExecutionOrder(12)]
    public sealed class KillingStage : MonoBehaviour
    {
        private void LateUpdate() => Killing.Pose(Time.deltaTime);
    }
}
