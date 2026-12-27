// Copyright (c) 2026 Koji Hasegawa.
// This software is released under the MIT License.

namespace TestHelper.Attributes
{
    /// <summary>
    /// The root GameObjects in the DontDestroyOnLoad scene.
    /// </summary>
    internal static class DontDestroyOnLoadObjects
    {
        /// <summary>
        /// Destroy the DontDestroyOnLoad objects, except the ones the test run depends on.
        /// Does nothing in Edit Mode.
        /// </summary>
        internal static void DestroyAll()
        {
        }
    }
}
