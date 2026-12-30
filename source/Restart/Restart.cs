using System;
using System.Collections.Generic;
using Mono.Cecil;

namespace CustomItems
{
    /// Runs from BepInEx/patchers, before the game's own code. After a crash or a forced close the game starts itself a second
    /// time in a safer graphics mode. The second game inherits these marks of BepInEx's loader, which then takes itself for already loaded.
    public static class Restart
    {
        /// BepInEx only accepts a patcher that has these two. Nothing is patched.
        public static IEnumerable<string> TargetDLLs { get; } = new string[0];
        public static void Patch(AssemblyDefinition assembly) { }

        public static void Initialize()
        {
            foreach (string mark in new[] { "DOORSTOP_INITIALIZED", "DOORSTOP_DISABLE" }) Environment.SetEnvironmentVariable(mark, null);
        }
    }
}
