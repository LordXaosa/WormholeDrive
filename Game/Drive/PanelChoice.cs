using System.Collections.ObjectModel;
using Keen.VRage.Library.Serialization;

namespace WormholeDrive.Game.Drive;

/// <summary>
/// One line of a list in the panel. The game writes out what is called Name on it; of a bare text it only says
/// "Element 0 - String".
/// </summary>
[GenerateAccessors]
public partial class PanelChoice(string name)
{
    public string Name { get; } = name;

    public override string ToString() => Name;

    /// <summary>The one of that name, if it is there.</summary>
    public static PanelChoice? Named(IEnumerable<PanelChoice> list, string? name) => list.FirstOrDefault(c => c.Name == name);

    /// <summary>A list of the same names, which goes on being the same as they change.</summary>
    public static ObservableCollection<PanelChoice> Mirror(ObservableCollection<string> names)
    {
        var list = new ObservableCollection<PanelChoice>(names.Select(n => new PanelChoice(n)));
        names.CollectionChanged += (_, _) => Follow(list, names);
        return list;
    }

    /// <summary>Only what differs is touched: what stays in the list stays chosen.</summary>
    private static void Follow(ObservableCollection<PanelChoice> list, IReadOnlyList<string> names)
    {
        for (int i = 0; i < names.Count; i++)
        {
            int at = i;
            while (at < list.Count && list[at].Name != names[i])
                at++;
            if (at == list.Count)
                list.Insert(i, new PanelChoice(names[i]));
            else if (at != i)
                list.Move(at, i);
        }
        while (list.Count > names.Count)
            list.RemoveAt(list.Count - 1);
    }
}
