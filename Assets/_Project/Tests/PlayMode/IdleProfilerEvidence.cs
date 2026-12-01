#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Baristack.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.Profiling;
using UnityEditorInternal;

namespace Baristack.Tests.PlayMode
{
    internal static class IdleProfilerEvidence
    {
        private const string EditorTaskAllocation = "UnitySynchronizationContext.ExecuteTasks() [Invoke] / GC.Alloc";

        internal static IEnumerator Capture()
        {
            var output = Environment.GetEnvironmentVariable("BARISTACK_PROFILE_DIR");
            if (string.IsNullOrWhiteSpace(output))
            {
                yield break;
            }

            var enabled = ProfilerDriver.enabled;
            var profileEditor = ProfilerDriver.profileEditor;
            ProfilerDriver.enabled = false;
            try
            {
                Directory.CreateDirectory(output);
                ProfilerDriver.ClearAllFrames();
                ProfilerDriver.profileEditor = false;
                ProfilerDriver.enabled = true;
                for (var frame = 0; frame < 12; frame++)
                {
                    yield return null;
                }

                var first = ProfilerDriver.lastFrameIndex + 2;
                for (var frame = 0; frame < 120; frame++)
                {
                    yield return null;
                }

                var last = ProfilerDriver.lastFrameIndex - 2;
                ProfilerDriver.enabled = false;
                Assert.That(ProfilerDriver.SaveProfile(Path.Combine(output, "idle-gameplay.data")), Is.True);
                VerifyGc(output, first, last);
            }
            finally
            {
                ProfilerDriver.profileEditor = profileEditor;
                ProfilerDriver.enabled = enabled;
            }
        }

        internal static IEnumerator CaptureL001AndHints(ScreenRouter router)
        {
            var output = Environment.GetEnvironmentVariable("BARISTACK_CL52_PROFILE_DIR");
            if (string.IsNullOrWhiteSpace(output))
            {
                yield break;
            }

            Directory.CreateDirectory(output);

            var frameRate = UnityEngine.Application.targetFrameRate;
            var enabled = ProfilerDriver.enabled;
            var profileEditor = ProfilerDriver.profileEditor;
            ProfilerDriver.enabled = false;
            try
            {
                UnityEngine.Application.targetFrameRate = 60;
                ProfilerDriver.ClearAllFrames();
                ProfilerDriver.profileEditor = false;
                ProfilerDriver.enabled = true;
                yield return null;
                yield return null;
                router.ShowGameplay(1);
                yield return new WaitForSecondsRealtime(0.8f);

                var session = router.Gameplay.Session;
                for (var warmup = 0; warmup < 2; warmup++)
                {
                    session.OnCupTapped(0);
                    yield return null;
                    session.OnCupTapped(2);
                    while (session.InputLocked)
                    {
                        yield return null;
                    }

                    session.Undo();
                    yield return new WaitForSecondsRealtime(0.25f);
                }

                ProfilerDriver.enabled = false;
                Assert.That(ProfilerDriver.SaveProfile(Path.Combine(output, "l001-load-and-warmup.data")), Is.True);
                WriteMarkers(output, "l001-load-markers.csv");
                ProfilerDriver.ClearAllFrames();
                ProfilerDriver.enabled = true;
                for (var frame = 0; frame < 12; frame++)
                {
                    yield return null;
                }

                var idleFirst = ProfilerDriver.lastFrameIndex + 2;
                for (var frame = 0; frame < 96; frame++)
                {
                    yield return null;
                }

                var idleLast = ProfilerDriver.lastFrameIndex - 2;
                session.OnCupTapped(0);
                yield return new WaitForSecondsRealtime(0.18f);
                var firstPourFrame = Time.frameCount;
                session.OnCupTapped(2);
                while (session.InputLocked)
                {
                    yield return null;
                }

                var pourFrameSpan = Time.frameCount - firstPourFrame;
                for (var frame = 0; frame < 8; frame++)
                {
                    yield return null;
                }

                ProfilerDriver.enabled = false;
                Assert.That(ProfilerDriver.SaveProfile(Path.Combine(output, "l001-editor.data")), Is.True);
                VerifyGc(output, idleFirst, idleLast);
                var firstPour = WriteMarkers(output, "l001-markers.csv");
                WritePourGc(output, firstPour, pourFrameSpan);

                ProfilerDriver.ClearAllFrames();
                ProfilerDriver.enabled = true;
                var hint = router.Gameplay.transform.Find("HintButton").GetComponent<UnityEngine.UI.Button>();
                var cue = router.Gameplay.transform.Find("BoardArea/HintCue");
                var batches = new List<string> { "level,batches" };
                foreach (var level in new[] { 27, 28, 29, 30, 30, 30 })
                {
                    router.ShowGameplay(level);
                    yield return new WaitForSecondsRealtime(0.45f);
                    batches.Add(FormattableString.Invariant($"{level},{UnityEditor.UnityStats.batches}"));
                    hint.onClick.Invoke();
                    var deadline = Time.realtimeSinceStartup + 3f;
                    while (!cue.gameObject.activeSelf && Time.realtimeSinceStartup < deadline)
                    {
                        yield return null;
                    }

                    Assert.That(cue.gameObject.activeSelf, Is.True, $"L{level:000} hint at the chosen cap");
                }

                for (var frame = 0; frame < 8; frame++)
                {
                    yield return null;
                }

                ProfilerDriver.enabled = false;
                Assert.That(ProfilerDriver.SaveProfile(Path.Combine(output, "hints-editor.data")), Is.True);
                File.WriteAllLines(Path.Combine(output, "batches.csv"), batches);
                WriteMarkers(output, "hint-markers.csv");
            }
            finally
            {
                UnityEngine.Application.targetFrameRate = frameRate;
                ProfilerDriver.profileEditor = profileEditor;
                ProfilerDriver.enabled = enabled;
            }
        }

        private static int WriteMarkers(string output, string filename)
        {
            var markers = new List<string> { "profiler_frame,marker,ms" };
            var firstPour = -1;
            for (var frame = ProfilerDriver.firstFrameIndex; frame <= ProfilerDriver.lastFrameIndex; frame++)
            {
                using var data = ProfilerDriver.GetRawFrameDataView(frame, 0);
                if (!data.valid)
                {
                    continue;
                }

                for (var sample = 0; sample < data.sampleCount; sample++)
                {
                    var name = data.GetSampleName(sample);
                    if (name != "Baristack.Pour" && name != "Baristack.Hint" && name != "Baristack.LevelLoad")
                    {
                        continue;
                    }

                    if (name == "Baristack.Pour" && firstPour < 0)
                    {
                        firstPour = frame;
                    }

                    markers.Add(FormattableString.Invariant($"{frame},{name},{data.GetSampleTimeMs(sample):F3}"));
                }
            }

            File.WriteAllLines(Path.Combine(output, filename), markers);
            return firstPour;
        }

        private static void WritePourGc(string output, int firstPour, int pourFrameSpan)
        {
            Assert.That(firstPour, Is.GreaterThanOrEqualTo(0), "Profiler captured the L001 pour");
            var allocations = new List<string> { "profiler_frame,main_thread_player_loop_gc_bytes" };
            var paths = new List<string>();
            var children = new List<int>();
            for (var frame = firstPour; frame <= firstPour + pourFrameSpan; frame++)
            {
                using var data = ProfilerDriver.GetHierarchyFrameDataView(frame, 0,
                    HierarchyFrameDataView.ViewModes.Default, HierarchyFrameDataView.columnGcMemory, false);
                Assert.That(data.valid, Is.True, $"Missing pour frame {frame}");
                children.Clear();
                data.GetItemChildren(data.GetRootItemID(), children);
                var playerLoop = children.Find(item => data.GetItemName(item) == "PlayerLoop");
                Assert.That(playerLoop, Is.Not.Zero);
                allocations.Add(FormattableString.Invariant(
                    $"{frame},{data.GetItemColumnDataAsFloat(playerLoop, HierarchyFrameDataView.columnGcMemory):F0}"));
                DescribeAllocations(data, playerLoop, frame.ToString(), paths);
            }

            File.WriteAllLines(Path.Combine(output, "pour-player-loop-gc.csv"), allocations);
            File.WriteAllLines(Path.Combine(output, "pour-allocation-paths.txt"), paths);
        }

        private static void VerifyGc(string output, int first, int last)
        {
            var items = new List<int>();
            var samples = new List<string> { "profiler_frame,main_thread_player_loop_gc_bytes" };
            var allocations = new List<string>();
            var quietStart = first;
            var longestStart = first;
            var longestLength = 0;
            for (var frame = first; frame <= last; frame++)
            {
                using var hierarchy = ProfilerDriver.GetHierarchyFrameDataView(frame, 0,
                    HierarchyFrameDataView.ViewModes.Default, HierarchyFrameDataView.columnGcMemory, false);
                if (!hierarchy.valid)
                {
                    quietStart = frame + 1;
                    continue;
                }

                items.Clear();
                hierarchy.GetItemChildren(hierarchy.GetRootItemID(), items);
                var playerLoop = items.Find(item => hierarchy.GetItemName(item) == "PlayerLoop");
                if (playerLoop == 0)
                {
                    quietStart = frame + 1;
                    continue;
                }

                var bytes = hierarchy.GetItemColumnDataAsFloat(playerLoop, HierarchyFrameDataView.columnGcMemory);
                samples.Add($"{frame},{bytes:F0}");
                if (bytes > 0f)
                {
                    DescribeAllocations(hierarchy, playerLoop, frame.ToString(), allocations);
                    quietStart = frame + 1;
                }
                else if (frame - quietStart + 1 > longestLength)
                {
                    longestStart = quietStart;
                    longestLength = frame - quietStart + 1;
                }
            }

            File.WriteAllLines(Path.Combine(output, "idle-player-loop-gc.csv"), samples);
            File.WriteAllLines(Path.Combine(output, "idle-allocation-paths.txt"), allocations);
            File.WriteAllText(Path.Combine(output, "idle-zero-range.txt"),
                $"Frames {longestStart}–{longestStart + longestLength - 1}: {longestLength} consecutive frames at 0 B GC Alloc.");
            Assert.That(longestLength, Is.GreaterThanOrEqualTo(30), "Consecutive idle frames with 0 B GC Alloc");
            // The Editor test host can drain its task queue between quiet frames. Keep those samples in the export.
            var unexpected = allocations.FindAll(path => !path.Contains(EditorTaskAllocation));
            Assert.That(unexpected, Is.Empty, "Unexpected allocation paths in the idle PlayerLoop");
        }

        private static void DescribeAllocations(HierarchyFrameDataView hierarchy, int item, string parent,
            List<string> allocations)
        {
            var bytes = hierarchy.GetItemColumnDataAsFloat(item, HierarchyFrameDataView.columnGcMemory);
            if (bytes <= 0f)
            {
                return;
            }

            var path = $"{parent} / {hierarchy.GetItemName(item)}";
            var children = new List<int>();
            hierarchy.GetItemChildren(item, children);
            var childBytes = 0f;
            foreach (var child in children)
            {
                DescribeAllocations(hierarchy, child, path, allocations);
                childBytes += hierarchy.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnGcMemory);
            }

            if (bytes > childBytes)
            {
                allocations.Add($"{path} ({bytes - childBytes:F0} B)");
            }
        }
    }
}
#endif
