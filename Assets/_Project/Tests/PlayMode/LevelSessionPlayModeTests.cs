using System.Collections;
using Baristack.Game.Content;
using Baristack.Game.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Baristack.Tests.PlayMode
{
    public sealed class LevelSessionPlayModeTests
    {
        private const string Level1Json =
            "{\"schemaVersion\":1,\"id\":\"L001\",\"index\":1,\"capacity\":4," +
            "\"cups\":[{\"layers\":[\"coffee\",\"coffee\",\"matcha\",\"matcha\"]}," +
            "{\"layers\":[\"matcha\",\"matcha\",\"coffee\",\"coffee\"]}," +
            "{\"layers\":[]},{\"layers\":[]}]," +
            "\"par\":3,\"parIsOptimal\":true,\"difficulty\":\"tutorial\"," +
            "\"source\":\"handmade\",\"seed\":0,\"tutorial\":\"tap_pour\"}";

        [UnityTest]
        public IEnumerator Level1_SolverMoves_WinWithThreeStars()
        {
            var level = LevelLoader.LoadFromJson(Level1Json);
            var session = new LevelSession();
            var won = false;
            session.LevelWon += () => won = true;
            session.Load(level);

            session.ApplySolverSolution();
            yield return null;

            Assert.That(won, Is.True);
            Assert.That(session.IsWon, Is.True);
            Assert.That(session.Stars, Is.EqualTo(3));
            Assert.That(session.Moves, Is.EqualTo(level.Par));
        }

        [UnityTest]
        public IEnumerator InvalidTap_DoesNotChangeBoard()
        {
            var level = LevelLoader.LoadFromJson(Level1Json);
            var session = new LevelSession();
            session.Load(level);

            var before = session.Board.Clone();
            session.OnCupTapped(2);
            Assert.That(session.SelectedIndex, Is.EqualTo(-1));
            Assert.That(session.Board.EqualsBoard(before), Is.True);

            session.OnCupTapped(0);
            Assert.That(session.SelectedIndex, Is.EqualTo(0));
            // L1: cup0 top=matcha, cup1 top=coffee → TopMismatch.
            session.OnCupTapped(1);
            Assert.That(session.Board.EqualsBoard(before), Is.True);
            Assert.That(session.Moves, Is.EqualTo(0));
            yield return null;
        }
    }
}
