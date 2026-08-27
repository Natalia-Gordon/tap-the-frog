using System.Collections.Generic;
using TapTheFrog.Data;
using UnityEngine;

namespace TapTheFrog.Data
{
    public static class MiniGameCatalog
    {
        public static IReadOnlyList<MiniGameDef> CreateDefaultCatalog()
        {
            return new List<MiniGameDef>
            {
                Create("stack_frogs", "Stack Frogs", false, new Color(0.475f, 0.667f, 0.094f)),   // MidGreen
                Create("jump_the_frog", "Jump the Frog", true, new Color(0.580f, 0.761f, 0.125f)), // Lime
                Create("frog_tower", "Frog Tower", false, new Color(0.784f, 0.859f, 0.180f)),     // Highlight
                Create("pond_race", "Pond Race", false, new Color(0.298f, 0.486f, 0.082f)),       // DarkGreen
                Create("lily_dash", "Lily Dash", false, new Color(0.922f, 0.376f, 0.404f)),       // Salmon
            };
        }

        static MiniGameDef Create(string id, string title, bool available, Color accent)
        {
            var def = ScriptableObject.CreateInstance<MiniGameDef>();
            def.id = id;
            def.title = title;
            def.isAvailable = available;
            def.accentColor = accent;
            def.sceneName = available ? "JumpTheFrog" : "";
            def.starTimeThresholds = new[] { 8f, 10f, 12f, 15f, 20f };
            return def;
        }
    }
}
