using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace BeyondApe
{
    /// <summary>One key of the lobby computer, for pointers. Fingertips are handled by the computer itself, which lets the cap travel with the finger.</summary>
    public sealed class ComputerKey : MonoBehaviour, IPointerDownHandler
    {
        public string id; public LobbyComputer computer;
        public void OnPointerDown(PointerEventData e) { if (e is TrackedDeviceEventData t && t.interactor is XRPokeInteractor) return; computer.Press(id); PlayerRig.Instance.Buzz(UiButton.HandOf(e), 0.4f, 0.02f); }
    }
}
