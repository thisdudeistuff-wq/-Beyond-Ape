using TMPro;

namespace BeyondApe
{
    /// <summary>The board on the lobby wall: who is here, and how to get your friends in.</summary>
    public sealed class TroopBoard : Panel
    {
        public UnityEngine.GameObject top; public TMP_Text count, code, kind, why; public TroopList list;
        protected override void OnEnable() { base.OnEnable(); list.Turned += Dirty; }
        protected override void OnDisable() { base.OnDisable(); list.Turned -= Dirty; }
        protected override void Draw()
        {
            RoomState r = Room; if (!r) return; top.SetActive(!list.Dialog); Put(count, $"{r.Count} of {Core.Catalog.MaxPlayers}"); Put(code, r.Info.code.ToString()); Session s = Session.Instance; Put(kind, (r.Info.open ? "Public lobby" : "Private lobby") + (s && s.Everywhere ? "" : ", this Wi-Fi only")); kind.color = s && s.Everywhere ? Palette.Dim : Palette.Bad; Put(why, s && !s.Everywhere ? s.Trouble : ""); list.Draw();
        }
    }
}
