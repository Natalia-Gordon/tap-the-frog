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
                Create("stack_frogs", "Stack Frogs", false, new Color(0.35f, 0.75f, 0.35f)),
                Create("jump_the_frog", "Jump the Frog", true, new Color(0.45f, 0.9f, 0.25f)),
                Create("frog_tower", "Frog Tower", false, new Color(0.95f, 0.55f, 0.2f)),
                Create("pond_race", "Pond Race", false, new Color(0.3f, 0.6f, 0.95f)),
                Create("lily_dash", "Lily Dash", false, new Color(0.2f, 0.8f, 0.7f)),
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
