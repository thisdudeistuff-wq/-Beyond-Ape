using System;
using System.Collections;
using BeyondApe.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BeyondApe.Tests
{
    /// <summary>Plays the real game from its first scene, with the keyboard standing in for a headset. Any error in the Console fails the test.</summary>
    public sealed class GameTests
    {
        private Keyboard keys; private InputSettings.EditorInputBehaviorInPlayMode was;

        [UnitySetUp]
        public IEnumerator Open()
        {
            was = InputSystem.settings.editorInputBehaviorInPlayMode; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; Application.runInBackground = true;
            keys = InputSystem.AddDevice<Keyboard>("Test Keyboard"); keys.MakeCurrent();
            if (!App.Instance) SceneManager.LoadScene("Boot");
            yield return Until(() => App.Instance && App.Instance.There && App.Instance.InLobby, 60, "the game never reached the lobby");
        }
        [UnityTearDown] public IEnumerator Close() { InputSystem.RemoveDevice(keys); InputSystem.settings.editorInputBehaviorInPlayMode = was; yield return null; }

        private static IEnumerator Until(Func<bool> done, float seconds, string why) { float end = Time.realtimeSinceStartup + seconds; while (!done()) { if (Time.realtimeSinceStartup > end) Assert.Fail(why); yield return null; } }
        private IEnumerator Hold(float seconds, params Key[] k) { InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return new WaitForSeconds(seconds); InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return null; }

        [UnityTest, Order(0)]
        public IEnumerator YouArriveInALobbyOfYourOwn()
        {
            Assert.IsTrue(Session.Instance.InRoom); Assert.IsTrue(Words.CodeAllowed(Session.Instance.Code)); Assert.IsTrue(RoomState.Instance.Me(out PlayerRow me)); Assert.AreEqual(Profile.Data.name, me.name.ToString()); Assert.IsTrue(RoomState.Instance.Leader); Assert.IsTrue(NetPlayer.Mine);
            yield return new WaitForSeconds(1); PlayerRig rig = PlayerRig.Instance; Assert.IsTrue(rig.Grounded || rig.Solver.hands[0].touching && rig.Solver.hands[1].touching, "the player is not standing on the floor"); Assert.Less(rig.Head.y, 0.65f, "nothing pulls the player down"); Assert.Less(PlayerRig.Instance.Velocity.magnitude, 0.3f, "the player drifts while resting");
        }

        [UnityTest, Order(1)]
        public IEnumerator ArmsPushYouAlongAndUp()
        {
            PlayerRig rig = PlayerRig.Instance; LevelMarker s = Level.Current.One("spawn"); rig.Spawn(s.transform.position, s.Yaw); yield return new WaitForSeconds(0.8f); Vector3 from = rig.Head; float far = 0, high = 0; bool touched = false;
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W)); for (float t = 0; t < 2.5f; t += Time.deltaTime) { yield return null; Vector3 d = rig.Head - from; d.y = 0; far = Mathf.Max(far, d.magnitude); touched |= rig.Solver.hands[0].touching || rig.Solver.hands[1].touching; }
            InputSystem.QueueStateEvent(keys, new KeyboardState()); Assert.IsTrue(touched, "the hands never touched the floor"); Assert.Greater(far, 1.2f, "pushing off the floor did not move the player");
            yield return new WaitForSeconds(1); float ground = rig.Head.y; InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Space)); for (float t = 0; t < 0.9f; t += Time.deltaTime) { yield return null; high = Mathf.Max(high, rig.Head.y - ground); }
            InputSystem.QueueStateEvent(keys, new KeyboardState()); Assert.Greater(high, 0.25f, "both hands down is a jump");
        }

        /// <summary>Unity's physics can be switched off for a whole project. Then the game's own floors have to carry you just as well. Runs last in the lobby: the copy stays in use there.</summary>
        [UnityTest, Order(3)]
        public IEnumerator YouCanMoveWithoutUnitysPhysics()
        {
            Assert.IsTrue(PhysicsWorld.Backup || PhysicsWorld.TakeOver("this is a test"), "there is no copy of the lobby to stand on"); yield return ArmsPushYouAlongAndUp();
        }

        [UnityTest, Order(1)]
        public IEnumerator TheLobbyComputerNeverKeepsTheKeyboard()
        {
            PlayerRig rig = PlayerRig.Instance; LobbyComputer pc = UnityEngine.Object.FindAnyObjectByType<LobbyComputer>(); Assert.IsTrue(pc); rig.Teleport(pc.transform.TransformPoint(new Vector3(0, 0.9f, -1.2f)), 0); yield return new WaitForSeconds(0.6f);
            pc.Press("A"); Assert.IsTrue(LobbyComputer.Focused); Mouse mouse = InputSystem.AddDevice<Mouse>("Test Mouse"); mouse.MakeCurrent(); InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(2, 2) }.WithButton(MouseButton.Left)); yield return null; yield return null;
            bool still = LobbyComputer.Focused; InputSystem.RemoveDevice(mouse); Assert.IsFalse(still, "clicking away has to give the keys back"); pc.Press("DELETE"); yield return null; LevelMarker s = Level.Current.One("spawn"); rig.Spawn(s.transform.position, s.Yaw); yield return new WaitForSeconds(0.3f); Assert.IsFalse(LobbyComputer.Focused, "walking away has to give the keys back");
        }

        [UnityTest, Order(1)]
        public IEnumerator TheLeaderCanCallAVoteOff()
        {
            RoomState room = RoomState.Instance; room.ReadyRpc(true); yield return Until(() => room.Info.phase == Phase.Vote, 5, "being ready on your own never started a vote"); room.VoteRpc(1, 1); yield return null; room.CancelRpc(); yield return null; yield return null;
            Assert.AreEqual(Phase.Lobby, room.Info.phase); Assert.AreEqual(0, room.Voted); Assert.IsFalse(App.Instance.vote.IsOpen); Assert.IsTrue(room.Me(out PlayerRow me)); Assert.IsFalse(me.ready);
        }

        [UnityTest, Order(1)]
        public IEnumerator EveryLobbyScreenHangsWhereItBelongs()
        {
            Panel[] all = Level.Current.GetComponentsInChildren<Panel>(); Assert.AreEqual(6, all.Length); foreach (Panel s in all) { Vector3 at = s.transform.position; Assert.Greater(at.x, 1, s.name + " is outside the lobby"); Assert.Greater(at.y, 0.5f, s.name + " is in the floor"); }
            Assert.AreEqual(0, MirrorSurface.Reflected & 1 << Layers.UI, "the mirror must not show what floats in front of your eyes"); yield return null;
        }

        [UnityTest, Order(2), Timeout(240000)]
        public IEnumerator EveryMapOpensRunsAndBringsYouHome([Values] MapId map)
        {
            RoomState room = RoomState.Instance; room.StartRpc(); yield return Until(() => room.Info.phase == Phase.Vote && App.Instance.vote.IsOpen, 5, "the vote never opened"); room.VoteRpc((byte)((int)map + 1), 0); yield return null; Assert.AreEqual(1, room.mapVotes[(int)map]); Assert.AreEqual(Phase.Vote, room.Info.phase, "still waiting for a difficulty");
            room.VoteRpc(0, 2); yield return Until(() => room.Info.phase == Phase.Countdown, 8, "voting on both never ended the vote"); Assert.AreEqual(map, room.Info.map); Assert.AreEqual(1, room.Info.difficulty); Assert.IsFalse(App.Instance.vote.IsOpen);
            yield return Until(() => Level.Current && !Level.Current.lobby && Level.Current.map == map && App.Instance.There, 60, $"{map} never opened"); GameDirector game = GameDirector.Instance; Assert.IsTrue(game, "nobody is running the expedition"); Assert.Greater(game.EntityCount, 5);
            yield return Until(() => MonsterActor.All.Count > 0, 40, "no monster came"); yield return Hold(3, Key.W); Assert.Less(PlayerRig.Instance.Head.y - Level.Current.Nav.bottom, 40); Assert.Greater(PlayerRig.Instance.Head.y, Level.Current.Nav.bottom - 1, "the player fell out of the map");
            room.AbandonRpc(); yield return Until(() => room.Info.phase == Phase.Results, 10, "no results"); yield return Until(() => App.Instance.InLobby && App.Instance.There, 60, "the group never got home"); Assert.AreEqual(Phase.Lobby, RoomState.Instance.Info.phase);
        }
    }
}
