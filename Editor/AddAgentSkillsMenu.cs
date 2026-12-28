// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

using System.IO;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace TestHelper.Editor
{
    /// <summary>
    /// Copy the agent skills bundled with this package into the project.
    /// </summary>
    public static class AddAgentSkillsMenu
    {
        private const string MenuPath = "Window/Test Helper/Add Agent Skills to Project/";
        private const string SkillsDirectoryName = "Skills~";

        [MenuItem(MenuPath + "Codex and others (.agents)")]
        private static void AddToAgentsMenuItem()
        {
            AddSkillsToProject(".agents");
        }

        [MenuItem(MenuPath + "Claude Code (.claude)")]
        private static void AddToClaudeMenuItem()
        {
            AddSkillsToProject(".claude");
        }

        private static void AddSkillsToProject(string agentDirectoryName)
        {
            var packageInfo = PackageInfo.FindForAssembly(typeof(AddAgentSkillsMenu).Assembly);
            if (packageInfo == null)
            {
                Debug.LogError("Test Helper package is not found.");
                return;
            }

            var source = Path.Combine(packageInfo.resolvedPath, SkillsDirectoryName);
            var projectRoot = Path.GetDirectoryName(Application.dataPath);
            var destination = Path.Combine(projectRoot, agentDirectoryName, "skills");

            CopyDirectory(source, destination);
            Debug.Log($"Added agent skills to {destination}");
        }

        private static void CopyDirectory(string source, string destination)
        {
            // Not FileUtil.CopyFileOrDirectory: it fails when the destination exists, so a second run after a package upgrade would not update the skills.
            Directory.CreateDirectory(destination);

            foreach (var file in Directory.GetFiles(source))
            {
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            }

            foreach (var directory in Directory.GetDirectories(source))
            {
                CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
            }
        }
    }
}
