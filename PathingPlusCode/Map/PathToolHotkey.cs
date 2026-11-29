using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace PathingPlus.PathingPlusCode.Map;

/// <summary>
/// The keyboard shortcut for the path tool, listed in Settings → Input beside the
/// game's own bindings so it can be rebound like any of them.
///
/// The game does not drive its shortcuts through Godot's input map. <c>NInputManager</c>
/// keeps its own action → key dictionaries, watches raw input, and synthesises an
/// <c>InputEventAction</c> when a binding matches; Settings → Input is built from lists
/// of remappable actions and edits those same dictionaries. So rather than watching for
/// a key press of its own — which would ignore any rebinding and fire twice for anyone
/// who had bound the key elsewhere — this action joins that system: registered with
/// Godot with no key event of its own, given a default, given a row title, and added to
/// the remappable lists so the settings screen builds it a row.
/// </summary>
internal static class PathToolHotkey
{
    /// <summary>Godot input action name. Namespaced so it cannot collide.</summary>
    public const string Action = "pathing_plus_path_tool";

    /// <summary>
    /// The key it starts on, and returns to under Reset to Default.
    ///
    /// The mouse-and-keyboard scheme uses A / S / D / X for the piles, E to confirm,
    /// M for the map, Space to peek and 1-0 for cards; Q is free, and sits next to the
    /// hand rather than across the keyboard from it.
    ///
    /// **Only that scheme gets a default.** Keyboard-only mode is a different map, and
    /// there Q is already the deck — a default is not worth a shortcut that opens two
    /// things at once. The row is still bindable in that column; it just starts empty.
    /// </summary>
    public const Key DefaultKey = Key.Q;

    private const string LocTable = "settings_ui";
    private const string TitleKey = "INPUT_SETTINGS.INPUT_TITLE." + Action;

    public static void Install()
    {
        // No key event of its own: NInputManager supplies the input, and a second
        // source would fire the shortcut twice and ignore any rebinding.
        if (!InputMap.HasAction(Action))
            InputMap.AddAction(Action);

        // Each row resolves its title through an indirection: this table maps the action
        // to a loc key, and the row reads that key out of `settings_ui`. Both halves
        // have to be there or the row throws while building itself. The text half is not
        // written here: mods initialise before the game builds its loc tables, so there
        // is no table yet — InputSettingsTitlePatch writes it as each row is built.
        NInputSettingsEntry.commandToLocTitle[Action] = Action;

        // The settings screen builds one row per action across the controller and
        // mouse-and-keyboard lists, so the second of those is what puts it on screen.
        // The keyboard-only list is what makes that column bindable.
        AddToRemappable(NInputManager.remappableMKbInputs);
        AddToRemappable(NInputManager.remappableKbOnlyInputs);
        // Deliberately not the controller list. Left off, the row simply says it has no
        // controller binding; added, the game's rebind path hands a button's previous
        // owner the button the rebound action used to have — and an action that starts
        // with none has nothing to hand over. Controller players already reach the tool
        // with the left stick click.

        // Last, once the default is in the patched table: the live map may already
        // have been built without it.
        InputDefaultsPatch.MergeIntoLiveMaps();
    }

    /// <summary>
    /// The row's visible text, in the table the row will look for it in.
    ///
    /// Re-asserted rather than set once: changing language replaces the whole table
    /// dictionary, and this key would go with it. It is called just before any row is
    /// built, which is the moment it has to be true — see
    /// <see cref="InputSettingsTitlePatch" />. Not from Install: the tables do not exist
    /// yet when mods initialise.
    ///
    /// The text (<c>input.path_tool</c>) says which mod the row came from as well as what
    /// it does, because a row appearing among the game's own bindings otherwise has no
    /// explanation. It is read here, at the point of use, because this is the one piece of
    /// the mod's text built on the very screen the language is changed from.
    /// </summary>
    public static void EnsureTitle() => ModStrings.Ensure(LocTable, TitleKey, ModText.Get("input.path_tool"));

    /// <summary>
    /// The key the shortcut is on right now, or null if it is unbound. Asked fresh each
    /// time rather than cached, so a rebind shows up without anything having to watch
    /// for it. <c>GetCurrentHotkey</c> picks the right map for the control scheme in
    /// use, which is why keyboard-only mode reports its own binding rather than Q.
    /// </summary>
    public static string? CurrentKeyLabel() => Guard.Run("Reading the path tool shortcut", () =>
    {
        var key = NInputManager.Instance?.GetCurrentHotkey(Action) ?? Key.None;
        // The game's own Settings rows print the enum name, warts and all — Key1 for
        // the 1 key. Matching it beats inventing a prettier name the rebinding screen
        // then contradicts.
        return key == Key.None ? null : key.ToString();
    }, null);

    private static void AddToRemappable(IReadOnlyList<StringName> inputs)
    {
        if (inputs.Any(existing => existing.ToString() == Action))
            return;
        if (inputs is List<StringName> list)
            list.Add(Action);
        else
            MainFile.Logger.Warn(
                $"Remappable input list is {inputs.GetType().Name}, not a mutable list. " +
                "The path tool shortcut will not appear in Settings → Input.");
    }
}

/// <summary>
/// The keyboard default, put where the game's own defaults live.
///
/// The defaults are the base every saved mapping is layered onto, and they are exactly
/// what Reset to Default restores — so writing the shortcut into them covers a fresh
/// profile, a returning one, and a reset alike. The one thing it cannot cover is a map
/// the game built before the patch existed; <see cref="MergeIntoLiveMaps" /> does that.
/// </summary>
[HarmonyPatch(typeof(NInputManager))]
internal static class InputDefaultsPatch
{
    [HarmonyPostfix]
    [HarmonyPatch("DefaultHotkeyInputMap", MethodType.Getter)]
    private static void AfterDefaultHotkeyInputMap(Dictionary<StringName, Key> __result) =>
        __result[PathToolHotkey.Action] = PathToolHotkey.DefaultKey;

    /// <summary>
    /// Redoes the game's own merge — defaults first, the player's saved keys over them —
    /// for any action the live maps are missing, now that the defaults include it.
    ///
    /// The patch above only helps if it exists when the game reads its defaults, and
    /// nothing promises that. <c>NInputManager</c> builds its maps once Steam Input has
    /// initialised; the mod loader first waits on a Steam Workshop query and only then
    /// runs mod initializers. When the input manager wins, as it does on 0.114, the maps
    /// are built from the unpatched table and the shortcut simply has no key — no error,
    /// nothing.
    ///
    /// Only missing actions are filled. The game saves the whole map whenever anything is
    /// rebound, so a key the player chose is already there and is never touched. A
    /// default is also held back when another action already has that key: while the
    /// shortcut was missing, a player could have given its key to something else, and
    /// one key opening two things is worse than a shortcut with none. That only applies
    /// here, though: when mods load first, the game's own merge layers the same save
    /// over the patched defaults with no such check. An empty map means the manager has
    /// not loaded yet, and it will read the patched defaults itself.
    /// </summary>
    internal static void MergeIntoLiveMaps()
    {
        if (NInputManager.Instance is not { } manager)
            return;
        Merge(manager, "_mKbInputMap", "DefaultHotkeyInputMap");
        Merge(manager, "_fKbInputMap", "DefaultKbOnlyInputMap");
    }

    private static void Merge(NInputManager manager, string liveField, string defaultsProperty)
    {
        if (LiveMap(manager, liveField) is not { } live)
            return;
        // Not loaded yet: the manager reads the patched defaults when it is.
        if (live.Count == 0)
            return;
        if (AccessTools.PropertyGetter(typeof(NInputManager), defaultsProperty)?.Invoke(null, null)
            is not Dictionary<StringName, Key> defaults)
        {
            MainFile.Logger.Warn($"NInputManager.{defaultsProperty} not found; shortcut defaults may be missing.");
            return;
        }
        foreach (var (action, key) in defaults)
        {
            if (live.ContainsKey(action))
                continue;
            if (live.FirstOrDefault(binding => binding.Value == key).Key is { } holder)
            {
                MainFile.Logger.Info($"{action} left without its default, {key}: {holder} already has it.");
                continue;
            }
            live[action] = key;
            MainFile.Logger.Info($"Input map was built before mods loaded; gave {action} its default, {key}.");
        }
    }

    /// <summary>
    /// Lets an action with no key in a map be rebound to a key another action holds.
    ///
    /// Rebinding swaps keys: the action that held the key is handed the rebound action's
    /// old one, read with <c>map[input]</c> and no check that it exists. An action with
    /// no entry — the shortcut in the keyboard-only map, which deliberately has no
    /// default — threw there, and the throw escaped the settings panel before it stopped
    /// listening, leaving it stuck waiting for a key. Seeding <c>Key.None</c> first turns
    /// the swap into what it means here: the previous holder becomes unbound, visibly, in
    /// the same list. Any action, not only this mod's, since the failure is the same.
    /// Taking E unbinds End Turn and Confirm together, because the game keeps those two
    /// on one key.
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NInputManager.ModifyMKbKey))]
    private static void BeforeModifyMKbKey(NInputManager __instance, StringName input) =>
        Guard.Run("Preparing a keyboard rebind", () => SeedUnbound(__instance, "_mKbInputMap", input));

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NInputManager.ModifyKbOnlyKey))]
    private static void BeforeModifyKbOnlyKey(NInputManager __instance, StringName input) =>
        Guard.Run("Preparing a keyboard-only rebind", () => SeedUnbound(__instance, "_fKbInputMap", input));

    private static void SeedUnbound(NInputManager manager, string liveField, StringName input) =>
        LiveMap(manager, liveField, "a rebind may fail")?.TryAdd(input, Key.None);

    /// <summary>
    /// Keeps an unbound action unbound. The game matches every map entry against each
    /// key's keycode with no check for <c>Key.None</c>, which it never needed: no vanilla
    /// entry holds it. Now that a rebind can leave one, a key event that carries no
    /// keycode would fire whatever was unbound. Such an event matches nothing in a
    /// vanilla map, so dropping it here changes nothing else.
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch("ProcessHotkeyInput")]
    private static bool BeforeProcessHotkeyInput(InputEvent inputEvent) => HasKeycode(inputEvent);

    [HarmonyPrefix]
    [HarmonyPatch("ProcessFkbInput")]
    private static bool BeforeProcessFkbInput(InputEvent inputEvent) => HasKeycode(inputEvent);

    private static bool HasKeycode(InputEvent inputEvent) =>
        inputEvent is not InputEventKey { Keycode: Key.None };

    private static Dictionary<StringName, Key>? LiveMap(NInputManager manager, string field,
        string consequence = "shortcut defaults may be missing")
    {
        if (AccessTools.Field(typeof(NInputManager), field)?.GetValue(manager) is Dictionary<StringName, Key> map)
            return map;
        MainFile.Logger.Warn($"NInputManager.{field} not found; {consequence}.");
        return null;
    }
}

/// <summary>
/// Makes sure the shortcut's row can name itself before it tries to.
///
/// <c>NInputSettingsEntry._Ready</c> reads its title out of the loc table with no
/// tolerance for a missing key — <c>GetRawText</c> throws, outside the formatter's own
/// catch — and a row that dies partway through <c>_Ready</c> leaves the signals it had
/// not yet connected to be disconnected on the way out. That is a broken Settings panel
/// for the game's own bindings, not just a missing row, so the entry is re-asserted
/// here rather than trusted to have survived since startup: setting the language
/// replaces the table dictionary and takes the key with it.
/// </summary>
[HarmonyPatch(typeof(NInputSettingsEntry), nameof(NInputSettingsEntry._Ready))]
internal static class InputSettingsTitlePatch
{
    [HarmonyPrefix]
    private static void BeforeReady() =>
        Guard.Run("Naming the path tool row in Settings", PathToolHotkey.EnsureTitle);
}
