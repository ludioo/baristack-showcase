using System.Collections.Generic;
using Baristack.Services.Audio;
using NUnit.Framework;
using UnityEditor;

namespace Baristack.Tests.EditMode.Unity
{
    public sealed class AudioServiceTests
    {
        [Test]
        public void SoundLibrary_AllCues_ReferenceTheApprovedImports()
        {
            const string root = "Assets/_Project/Audio/";
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>(root + "SoundEffects.asset");
            Assert.That(library, Is.Not.Null);
            var clips = new (SfxId cue, string file)[]
            {
                (SfxId.Tap, "Sfx/tap.ogg"),
                (SfxId.Pour, "Sfx/pour.ogg"),
                (SfxId.Invalid, "Sfx/invalid.ogg"),
                (SfxId.CupComplete, "Sfx/cup-complete.ogg"),
                (SfxId.Win, "Jingles/win.ogg"),
                (SfxId.Star, "Jingles/star.ogg"),
                (SfxId.Coin, "Sfx/coin.ogg"),
                (SfxId.Button, "Sfx/button.ogg"),
                (SfxId.PanelOpen, "Sfx/panel-open.ogg"),
            };

            foreach (var (cue, file) in clips)
            {
                var clip = library.ClipFor(cue);
                Assert.That(clip, Is.Not.Null, cue.ToString());
                Assert.That(AssetDatabase.GetAssetPath(clip), Is.EqualTo(root + file));
            }
        }

        [Test]
        public void Play_WhenMuted_StopsActivePlaybackAndIgnoresNewCuesUntilEnabled()
        {
            var played = new List<SfxId>();
            var stops = 0;
            var audio = new AudioService(played.Add, () => stops++);
            audio.SetEnabled(true);
            audio.Play(SfxId.Win);
            audio.SetEnabled(false);
            audio.Play(SfxId.Tap);
            audio.Unlock();
            audio.Play(SfxId.Invalid);

            CollectionAssert.AreEqual(new[] { SfxId.Win }, played);
            Assert.That(stops, Is.EqualTo(1));

            audio.SetEnabled(true);
            CollectionAssert.AreEqual(new[] { SfxId.Win }, played);
            audio.Play(SfxId.Button);
            CollectionAssert.AreEqual(new[] { SfxId.Win, SfxId.Button }, played);
        }

        [Test]
        public void Unlock_WhenGestureIsRequired_EnablesFutureCuesWithoutReplayingEarlierCues()
        {
            var played = new List<SfxId>();
            var audio = new AudioService(played.Add, () => { }, requiresGesture: true);
            audio.SetEnabled(true);
            audio.Play(SfxId.PanelOpen);
            audio.Play(SfxId.Coin);
            Assert.That(played, Is.Empty);

            audio.Unlock();
            Assert.That(played, Is.Empty);
            audio.Play(SfxId.Tap);
            audio.Unlock();
            audio.Play(SfxId.Pour);
            CollectionAssert.AreEqual(new[] { SfxId.Tap, SfxId.Pour }, played);
        }
    }
}
