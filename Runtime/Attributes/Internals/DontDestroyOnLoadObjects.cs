// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TestHelper.Attributes.Internals
{
    /// <summary>
    /// The root GameObjects in the DontDestroyOnLoad scene.
    /// </summary>
    internal static class DontDestroyOnLoadObjects
    {
        private const string TestRunnerName = "Code-based tests runner";
        private static readonly List<GameObject> s_roots = new List<GameObject>();

        /// <summary>
        /// Destroy the DontDestroyOnLoad objects, except the ones the test run depends on, and wait until they are gone.
        /// Does nothing in Edit Mode.
        /// </summary>
        internal static IEnumerator DestroyAll()
        {
            if (!Application.isPlaying)
            {
                yield break;
            }

            // Not Object.FindObjectsByType: it misses inactive GameObjects on the Unity versions that cannot
            // include them. The DontDestroyOnLoad scene is reachable only through a GameObject in it, so a probe
            // is put there; the probe is one of the roots and is destroyed with them.
            var probe = new GameObject("DontDestroyOnLoad probe");
            Object.DontDestroyOnLoad(probe);

            s_roots.Clear();
            probe.scene.GetRootGameObjects(s_roots);
            foreach (var root in s_roots)
            {
                // Not only the name: a hidden root is one a package keeps for itself (e.g., Unity IAP),
                // and the test cannot recreate it.
                if (root.name == TestRunnerName || (root.hideFlags & HideFlags.HideInHierarchy) != 0)
                {
                    continue;
                }

                Object.Destroy(root);
            }

            // Not Object.DestroyImmediate, which Unity advises against in a running game: Object.Destroy takes
            // effect at the end of the frame, so wait for it.
            yield return null;
        }
    }
}
