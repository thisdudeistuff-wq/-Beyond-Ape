using TMPro;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Comfort, sound, picture and gore. The same controls sit on the lobby wall and in the wrist menu.</summary>
    public sealed class SettingsScreen : Panel
    {
        public UiChoice tabs = new UiChoice(); public GameObject[] pages = new GameObject[4];
        [Header("Movement")] public UiChoice turn = new UiChoice(); public UiChoice angle = new UiChoice(), menuHand = new UiChoice(); public GameObject angleRow; public UiSlide turnSpeed = new UiSlide(), vignette = new UiSlide(), haptics = new UiSlide();
        [Header("Sound")] public UiSlide master = new UiSlide(); public UiSlide voice = new UiSlide(), effects = new UiSlide(), ambience = new UiSlide(); public UiSwitch mic = new UiSwitch(), pushToTalk = new UiSwitch();
        [Header("Game")] public UiChoice detail = new UiChoice(); public UiSlide brightness = new UiSlide(); public UiSwitch names = new UiSwitch(), captions = new UiSwitch(); public TMP_Text speed;
        [Header("Gore")] public UiChoice gore = new UiChoice(); public UiSlide blood = new UiSlide(); public UiSwitch insides = new UiSwitch(), bloodyView = new UiSwitch(), softScares = new UiSwitch(); public TMP_Text about;
        private static readonly int[] Angles = { 30, 45, 60, 90 }; private int tab; private float fps = 72;
        private void Awake()
        {
            tabs.Bind(i => { tab = i; Dirty(); }); turn.Bind(i => Settings.Set(s => s.turn = (TurnStyle)i)); angle.Bind(i => Settings.Set(s => s.turnAngle = Angles[i])); menuHand.Bind(i => Settings.Set(s => s.leftMenu = i == 0)); turnSpeed.Bind(v => Settings.Set(s => s.turnSpeed = Mathf.RoundToInt(40 + v * 200))); vignette.Bind(v => Settings.Set(s => s.vignette = v)); haptics.Bind(v => Settings.Set(s => s.haptics = v));
            master.Bind(v => Settings.Set(s => s.master = v)); voice.Bind(v => Settings.Set(s => s.voice = v)); effects.Bind(v => Settings.Set(s => s.effects = v)); ambience.Bind(v => Settings.Set(s => s.ambience = v)); mic.Bind(_ => { MicCapture.Instance.Toggle(); Dirty(); }); pushToTalk.Bind(v => Settings.Set(s => s.pushToTalk = v));
            detail.Bind(i => Settings.Set(s => s.detail = (Detail)i)); brightness.Bind(v => Settings.Set(s => s.brightness = 0.6f + v * 0.9f)); names.Bind(v => Settings.Set(s => s.names = v)); captions.Bind(v => Settings.Set(s => s.captions = v)); 
            gore.Bind(Choose); blood.Bind(v => Settings.Set(s => s.blood = v * Gore.Most)); insides.Bind(v => Settings.Set(s => s.insides = v)); bloodyView.Bind(v => Settings.Set(s => s.bloodyView = v)); softScares.Bind(v => Settings.Set(s => s.softScares = v));
        }
        /// <summary>Picking a level drops a taste of it on the floor in front of you.</summary>
        private static void Choose(int i)
        {
            Gore.Pick((GoreLevel)i); PlayerRig rig = PlayerRig.Instance; if (Blood.Instance && rig) Blood.Instance.Burst(rig.Head + rig.Forward * 0.7f + Vector3.down * 0.35f, Vector3.up * (0.8f * Gore.Force), 9, 0.7f * Gore.Force);
        }
        protected override float Every => tab == 2 ? 0.5f : 0;
        private void Update() => fps = Mathf.Lerp(fps, 1 / Mathf.Max(0.001f, Time.unscaledDeltaTime), 0.05f);
        protected override void Draw()
        {
            tabs.Show(tab); for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == tab); SettingsData s = Settings.Data;
            if (tab == 0) { turn.Show((int)s.turn); bool smooth = s.turn == TurnStyle.Smooth; angleRow.SetActive(!smooth); turnSpeed.row.SetActive(smooth); angle.Show(System.Array.IndexOf(Angles, s.turnAngle)); turnSpeed.Show((s.turnSpeed - 40) / 200f, s.turnSpeed + "\u00b0/s"); vignette.Show(s.vignette); haptics.Show(s.haptics); menuHand.Show(s.leftMenu ? 0 : 1); }
            else if (tab == 1) { master.Show(s.master); voice.Show(s.voice); effects.Show(s.effects); ambience.Show(s.ambience); MicState m = MicCapture.Instance.State; mic.Show(m == MicState.On); Put(mic.sub, m == MicState.Blocked ? "No microphone, or it isn\u2019t allowed" : m == MicState.On ? "Friends nearby can hear you" : "Turn on for voice chat"); pushToTalk.Show(s.pushToTalk); Put(pushToTalk.sub, ControlNames.Talk(PlayerRig.Instance.controls[0].style)); }
            else if (tab == 2) { detail.Show((int)s.detail); brightness.Show((s.brightness - 0.6f) / 0.9f, Mathf.RoundToInt(s.brightness * 100) + "%"); names.Show(s.names); captions.Show(s.captions); Put(speed, $"{Mathf.RoundToInt(fps)}{(Quality.Wanted > 0 ? " of " + Quality.Wanted : "")} frames a second. {Quality.Now}"); }
            else { gore.Show((int)s.gore); blood.Show(s.blood / Gore.Most, Mathf.RoundToInt(s.blood * 100) + "%"); insides.Show(s.insides); bloodyView.Show(s.bloodyView); softScares.Show(s.softScares); Put(about, s.softScares ? "Gentler scares is on: bodies stay in one piece." : s.gore == GoreLevel.Tame ? "A few drops, and cuts are covered over." : s.gore == GoreLevel.Savage ? "It gushes, it sprays, and it goes everywhere." : "Cuts bleed, and blood runs and pools."); }
        }
    }
}
