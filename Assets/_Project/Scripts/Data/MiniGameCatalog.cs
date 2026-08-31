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
                Create("stack_frogs", "Stack Frogs", false, new Color(0.28f, 0.92f, 0.18f)),
                Create("jump_the_frog", "Jump the Frog", true, new Color(0.55f, 1.00f, 0.05f)),
                Create("frog_tower", "Frog Tower", false, new Color(1.00f, 0.72f, 0.05f)),
                Create("pond_race", "Pond Race", false, new Color(0.10f, 0.78f, 1.00f)),
                Create("lily_dash", "Lily Dash", false, new Color(1.00f, 0.28f, 0.58f)),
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
            def.starTimeThresholds = new[] { 60f, 90f, 120f, 180f, 240f };
            return def;
        }
    }
}
