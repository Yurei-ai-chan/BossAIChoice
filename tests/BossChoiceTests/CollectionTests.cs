using System.Collections.Generic;
using System.Linq;
using BossAIChoice.Adapters;

namespace BossChoiceTests;

static class CollectionTests
{
    static string Text(IEnumerable<int> types) => string.Join(" ", types.Order());

    public static void Added_types_leave_what_was_there_before()
    {
        HashSet<int> set = [4, 127];
        var added = new AddedTypes(() => set);
        added.Add([4, 5]);
        added.Add([127, 128]);
        Check.Equal("4 5 127 128", Text(set), "all in");
        added.Remove([4, 5]);
        Check.Equal("4 127 128", Text(set), "one group out");
        added.Remove([127, 128]);
        Check.Equal("4 127", Text(set), "as before");
        added.Remove([4, 5, 127, 128]);
        Check.Equal("4 127", Text(set), "nothing twice");
    }

    public static void Added_types_live_with_a_set_that_was_replaced_or_is_gone()
    {
        HashSet<int> set = [];
        var added = new AddedTypes(() => set);
        added.Add([4, 5]);
        set = [9];
        added.Remove([4]);
        Check.Equal("9", Text(set), "the new set");
        set = null;
        added.Remove([5]);
    }

    public static void Hidden_entries_come_back_as_the_same_objects()
    {
        string[] array = ["a", null, "c", "d"];
        string a = array[0], c = array[2];
        var hidden = new HiddenEntries(() => array);
        hidden.Hide([0, 1]);
        hidden.Hide([2]);
        Check.True(array is [null, null, null, "d"], "taken out");
        hidden.PutBack([0, 1]);
        Check.True(ReferenceEquals(a, array[0]) && array[1] == null && array[2] == null, "one group back");
        hidden.PutBack([2]);
        Check.True(ReferenceEquals(c, array[2]), "the other back");
    }

    public static void Hidden_entries_beyond_the_end_are_ignored()
    {
        string[] array = ["a", "b"];
        var hidden = new HiddenEntries(() => array);
        hidden.Hide([1, 2, 700]);
        Check.True(array is ["a", null], "taken out");
        hidden.PutBack([2, 700]);
        array = ["c"];
        hidden.PutBack([1]);
        Check.True(array is ["c"], "a shorter array");
    }

    public static void Hidden_entries_do_not_overwrite()
    {
        string[] array = ["a"];
        var hidden = new HiddenEntries(() => array);
        hidden.Hide([0]);
        array[0] = "new";
        hidden.PutBack([0]);
        Check.Equal("new", array[0], "somebody else's entry");
        hidden.Hide([0]);
        array = null;
        hidden.PutBack([0]);
        // Without anything to hide, the array is not needed.
        hidden.Hide([]);
    }
}
