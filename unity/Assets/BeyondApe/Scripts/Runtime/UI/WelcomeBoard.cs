using TMPro;

namespace BeyondApe
{
    /// <summary>How to move, on the wall you pass on the way in. Names the buttons of the controllers you are holding.</summary>
    public sealed class WelcomeBoard : Panel
    {
        public TMP_Text lamp, more; protected override float Every => 2;
        protected override void Draw() { PadStyle p = PlayerRig.Instance.controls[0].style; Put(lamp, ControlNames.Lamp(p) + " for your chest lamp. Monsters can see it too."); Put(more, $"{ControlNames.Turn(p)}. {ControlNames.Menu(p)} to open your wrist menu. The computer by the arch sets your name, color and lobby code. Step into any of the three doors to vote on where to go."); }
    }
}
