using System.Linq;
using DnD4e.Core.Content;

namespace DnD4e.Presentation.UI
{
    /// <summary>A power's description for the screens: its name, the corpus text it was imported from, and whether it can be used yet.</summary>
    public static class PowerText
    {
        public static string Full(PowerDefinition p)
        {
            var lines = p.Text.Count > 0 ? p.Text : Enumerable.Empty<string>();
            string body = string.Join("\n", lines);
            string head = $"<b>{p.Name}</b>";
            if (p.Source != null && !string.IsNullOrEmpty(p.Source.Heading))
            {
                int dash = p.Source.Heading.IndexOf('—');
                if (dash > 0) head += $"   <color=#9aa0a8>{p.Source.Heading.Substring(dash + 1).Trim()}</color>";
            }
            string note = p.Unsupported != null ? $"\n<color=#ffb070>Not playable in combat yet. The game can't handle this part yet: {p.Unsupported}</color>" : "";
            return head + "\n" + body + note;
        }
    }
}
