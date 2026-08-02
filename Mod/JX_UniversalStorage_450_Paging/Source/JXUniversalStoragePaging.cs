using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

public class JXUniversalStoragePagingMod : IModApi
{
    public void InitMod(Mod modInstance)
    {
        try
        {
            Harmony harmony =
                new Harmony(
                    "jx.7dtd.storage.universal.450.globalcraftable.v077");

            harmony.PatchAll(
                Assembly.GetExecutingAssembly());

            // Do not rely only on Localization.csv. Some V3.0.1(b4)
            // installations do not add this mod to the localization scan
            // even when the file exists. Patch the game's Localization
            // string lookup directly for our own custom keys.
            JXStorageRuntimeLocalizationPatch
                .Install(harmony);

            JXStorageLootSetSlotsRuntimePatch
                .Install(harmony);

            JXStorageLootLifecycleRuntimePatch
                .Install(harmony);

            // V3.0.1(b4) uses XUiC_LootContainer.HandleLootSlotChangedEvent
            // for real container edits. The older base-grid patch did not
            // intercept this method, so page 2 local slot 0 was written into
            // backend slot 0 instead of global slot 90.
            JXStorageLootSlotEventRuntimePatch
                .Install(harmony);

            // v0.5.1 already contained the native sort interceptor class,
            // but InitMod never installed it. That omission allowed the
            // game's 90-slot organizer to run against the 450-slot backend.
            JXStorageSortRuntimePatch
                .Install(harmony);

            Log.Out(
                "[JXUniversalStorage] Loaded v0.7.7. " +
                "One shared windowLooting pager for 511 generated official storage visuals plus legacy storage blocks; " +
                "special-function appliances, plumbing and vehicle wrecks are excluded; " +
                "true 90-slot slicing, render isolation, 450-slot snapshot protection, anti-freeze sorting and five pages.");
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage] Initialization failed: " +
                ex);
        }
    }
}

internal sealed class JXStorageLootSlotChangeState
{
    internal bool Active;
    internal int GlobalIndex;
    internal int LocalIndex;
    internal ItemStack[] FullBefore;
}

internal static class JXStorageLootState
{
    internal const int PageSize = 90;
    internal const int PageCount = 5;
    internal const int TotalSlots = PageSize * PageCount;
    internal const int MinimumOccupiedSlots = 0;
    internal const int MaximumOccupiedSlots = 0;
    internal const string ViewContainerName = "playerWoodWritableStorage";

    private static readonly HashSet<int> OccupancyNormalizedBackends =
        new HashSet<int>();
    private static readonly object OccupancySync = new object();

    private static readonly BindingFlags StackMemberFlags =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly string[] StackCountNames =
        new string[]
        {
            "count", "Count",
            "stackCount", "StackCount",
            "amount", "Amount",
            "quantity", "Quantity",
            "qty", "Qty"
        };

    private static readonly FieldInfo StackCountField =
        FindStackCountField();
    private static readonly PropertyInfo StackCountProperty =
        FindStackCountProperty();
    private static readonly MethodInfo StackGetCountMethod =
        FindStackCountMethod(
            new string[] { "GetCount", "GetStackCount", "GetAmount", "GetQuantity" },
            Type.EmptyTypes,
            typeof(int));
    private static readonly MethodInfo StackSetCountMethod =
        FindStackCountMethod(
            new string[] { "SetCount", "SetStackCount", "SetAmount", "SetQuantity" },
            new Type[] { typeof(int) },
            typeof(void));

    private static bool warnedCountMemberMissing;
    private static bool warnedPagerVisibility;

    private static readonly HashSet<string> PagedContainerNames =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "playerWoodWritableStorage",
            "playerIronWritableStorage",
            "JXPlayerStorage450",

            "playerSteelWritableStorage",
            "playerSteelStorage",
            "playerSteelStorageBox",

            "playerRefrigerator",
            "playerRefrigeratorStorage",
            "playerFridgeStorage",
            "playerFridge",
            "playerFreezer",
            "playerFreezerStorage",
            "playerCommercialFreezer",
            "playerCommercialFreezerStorage",
            "playerRefrigeratedDisplay",
            "playerRefrigeratedDisplayStorage",
            "playerRefrigeratedCase",
            "playerRefrigeratedCaseStorage",
            "playerColdCase",
            "playerColdCaseStorage",

            "playerIceMachine",
            "playerIceMachineStorage",
            "JXSteelStoragePlayer",
            "JXStainlessFridgePlayer",
            "JXLargeGlassFreezerPlayer",
            "JXSmallDrinkCoolerPlayer",
            "JXRetroFridgePlayer",
            "JXIceMachinePlayer",
            "JXMetalCabinetPlayer",
            "JXGreenLowCabinetPlayer",

            "playerGunSafe",
            "playerGunSafeStorage",
            "playerWeaponSafeStorage",

            "playerCooler",
            "playerCoolerStorage",
            "playerColdStorage",

            "playerMetalCabinet",
            "playerMetalCabinetStorage",
            "playerMetalLockerStorage",

            "playerCabinet",
            "playerCabinetStorage",
            "playerStorageCabinet",
            "playerGreenStorageCabinet",
            "playerGreenShortStorageCabinet",
            "playerShortGreenStorageCabinet",
            "playerCupboard",
            "playerCupboardStorage",
            "playerLocker",
            "playerLockerStorage"
        };

    internal static bool Active;
    internal static bool Refreshing;
    internal static bool ChangingPage;
    internal static int CurrentPage;
    internal static object ActiveBackend;
    internal static XUiC_LootContainer ActiveGrid;
    internal static XUiC_TabSelector ActiveSelector;
    internal static ItemStack[] FullSlots;

    private static bool loggedVisibleControllerCount;

    private static bool warnedReadFailure;
    private static bool warnedWriteFailure;
    private static readonly HashSet<int> DiagnosedBackends = new HashSet<int>();
    private static readonly object DiagnosticSync = new object();

    private static readonly HashSet<int> DiagnosedLootControllers =
        new HashSet<int>();
    private static readonly object LootControllerDiagnosticSync =
        new object();

    private static readonly BindingFlags ControllerMemberFlags =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly MethodInfo LootSetStacksMethod =
        typeof(XUiC_LootContainer).GetMethod(
            "SetStacks",
            ControllerMemberFlags,
            null,
            new Type[] { typeof(ItemStack[]) },
            null);

    private static readonly PropertyInfo ControllerItemStackProperty =
        typeof(XUiC_ItemStack).GetProperty(
            "ItemStack",
            ControllerMemberFlags);

    private static readonly MethodInfo ControllerForceSetItemStackMethod =
        FindControllerItemStackMethod(
            new string[]
            {
                "ForceSetItemStack",
                "SetItemStack",
                "set_ItemStack"
            },
            true);

    private static readonly MethodInfo ControllerForceRefreshItemStackMethod =
        FindControllerItemStackMethod(
            new string[]
            {
                "ForceRefreshItemStack",
                "RefreshItemStack",
                "Refresh"
            },
            false);

    private static bool loggedControllerSetter;
    private static bool warnedControllerSetterMissing;
    private static bool loggedRenderMutationRestore;
    private static bool warnedRenderMutationRestoreFailure;
    private static float lastGlobalSortTime = -100f;
    private static bool loggedLootOrganizerScope;
    private static bool loggedBagOrganizerScope;

    private static bool deferredRefreshRunning;
    private static int deferredRefreshVersion;
    private static int deferredRefreshRequestCount;
    private static bool globalSortInProgress;
    private static float lastPageSwitchTime = -100f;

    // Deduplicate the same slot callback when both the loot-specific event
    // and the base item-grid event fire during the same Unity frame.
    private static int lastDirectSlotWriteFrame = -1;
    private static int lastDirectSlotWriteGlobalIndex = -1;
    private static string lastDirectSlotWriteSignature;
    private static bool loggedExactPageSlotMapping;

    private static object lastRenderedBackend;
    private static int lastRenderedPage = -1;
    private static string lastRenderedSignature;
    private static int lastRenderedOccupied = -1;

    internal static int Offset
    {
        get { return CurrentPage * PageSize; }
    }

    private static MethodInfo FindControllerItemStackMethod(
        string[] names,
        bool requiresItemStackParameter)
    {
        MethodInfo[] methods =
            typeof(XUiC_ItemStack).GetMethods(
                ControllerMemberFlags);

        for (int n = 0;
             n < names.Length;
             n++)
        {
            for (int i = 0;
                 i < methods.Length;
                 i++)
            {
                MethodInfo method =
                    methods[i];

                if (!method.Name.Equals(
                        names[n],
                        StringComparison.Ordinal))
                {
                    continue;
                }

                ParameterInfo[] parameters =
                    method.GetParameters();

                if (requiresItemStackParameter)
                {
                    if (parameters.Length == 1 &&
                        parameters[0].ParameterType == typeof(ItemStack))
                    {
                        return method;
                    }
                }
                else if (parameters.Length == 0)
                {
                    return method;
                }
            }
        }

        return null;
    }

    private static FieldInfo FindStackCountField()
    {
        Type type = typeof(ItemStack);

        for (int i = 0; i < StackCountNames.Length; i++)
        {
            FieldInfo exact = type.GetField(StackCountNames[i], StackMemberFlags);
            if (exact != null && IsIntegerType(exact.FieldType))
            {
                return exact;
            }
        }

        FieldInfo[] fields = type.GetFields(StackMemberFlags);
        for (int i = 0; i < fields.Length; i++)
        {
            string lower = fields[i].Name.ToLowerInvariant();
            if ((lower.IndexOf("count") >= 0 ||
                 lower.IndexOf("amount") >= 0 ||
                 lower.IndexOf("quantity") >= 0) &&
                IsIntegerType(fields[i].FieldType))
            {
                return fields[i];
            }
        }

        return null;
    }

    private static PropertyInfo FindStackCountProperty()
    {
        Type type = typeof(ItemStack);

        for (int i = 0; i < StackCountNames.Length; i++)
        {
            PropertyInfo exact =
                type.GetProperty(StackCountNames[i], StackMemberFlags);
            if (exact != null &&
                exact.GetIndexParameters().Length == 0 &&
                IsIntegerType(exact.PropertyType))
            {
                return exact;
            }
        }

        PropertyInfo[] properties = type.GetProperties(StackMemberFlags);
        for (int i = 0; i < properties.Length; i++)
        {
            string lower = properties[i].Name.ToLowerInvariant();
            if ((lower.IndexOf("count") >= 0 ||
                 lower.IndexOf("amount") >= 0 ||
                 lower.IndexOf("quantity") >= 0) &&
                properties[i].GetIndexParameters().Length == 0 &&
                IsIntegerType(properties[i].PropertyType))
            {
                return properties[i];
            }
        }

        return null;
    }

    private static MethodInfo FindStackCountMethod(
        string[] names,
        Type[] parameterTypes,
        Type expectedReturnType)
    {
        Type type = typeof(ItemStack);

        for (int i = 0; i < names.Length; i++)
        {
            MethodInfo method =
                type.GetMethod(
                    names[i],
                    StackMemberFlags,
                    null,
                    parameterTypes,
                    null);

            if (method != null &&
                (expectedReturnType == null ||
                 method.ReturnType == expectedReturnType))
            {
                return method;
            }
        }

        return null;
    }

    private static bool IsIntegerType(Type type)
    {
        return type == typeof(int) ||
               type == typeof(uint) ||
               type == typeof(short) ||
               type == typeof(ushort) ||
               type == typeof(byte) ||
               type == typeof(sbyte) ||
               type == typeof(long) ||
               type == typeof(ulong);
    }

    internal static bool IsPagedContainerName(string name)
    {
        return !string.IsNullOrEmpty(name) && PagedContainerNames.Contains(name);
    }

    private static readonly HashSet<int> DiagnosedTargetObjects =
        new HashSet<int>();

    private static readonly object TargetDiagnosticSync =
        new object();

    internal static bool IsTargetPlayerStorage(
        XUiC_LootContainer controller,
        object backend,
        ItemStack[] visibleOrFullSlots)
    {
        string targetMarker =
            FindPlayerStorageMarker(
                controller,
                0,
                new HashSet<int>());

        if (string.IsNullOrEmpty(targetMarker))
        {
            targetMarker =
                FindPlayerStorageMarker(
                    backend,
                    0,
                    new HashSet<int>());
        }

        if (!string.IsNullOrEmpty(targetMarker))
        {
            LogTargetOnce(
                controller,
                backend,
                targetMarker,
                visibleOrFullSlots);

            return true;
        }

        ItemStack[] backendSlots =
            ReadBackendSlots(backend);

        bool exactSize =
            (visibleOrFullSlots != null &&
             visibleOrFullSlots.Length == TotalSlots) ||
            (backendSlots != null &&
             backendSlots.Length == TotalSlots);

        if (exactSize)
        {
            LogTargetOnce(
                controller,
                backend,
                "450-slot unified backend",
                visibleOrFullSlots);
        }

        return exactSize;
    }

    private static string FindPlayerStorageMarker(
        object current,
        int depth,
        HashSet<int> visited)
    {
        if (current == null ||
            depth > 5)
        {
            return null;
        }

        string directString =
            current as string;

        if (IsPlayerStorageMarker(directString))
        {
            return directString;
        }

        LootContainer directContainer =
            current as LootContainer;

        if (directContainer != null &&
            IsPlayerStorageMarker(
                directContainer.Name))
        {
            return directContainer.Name;
        }

        int key =
            RuntimeHelpers.GetHashCode(current);

        if (visited.Contains(key))
        {
            return null;
        }

        visited.Add(key);

        Type type =
            current.GetType();

        while (type != null &&
               type != typeof(object))
        {
            BindingFlags flags =
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.DeclaredOnly;

            PropertyInfo[] properties;

            try
            {
                properties =
                    type.GetProperties(flags);
            }
            catch
            {
                properties =
                    new PropertyInfo[0];
            }

            for (int i = 0;
                 i < properties.Length;
                 i++)
            {
                PropertyInfo property =
                    properties[i];

                if (property.GetIndexParameters().Length != 0)
                {
                    continue;
                }

                object value = null;

                try
                {
                    value =
                        property.GetValue(
                            current,
                            null);
                }
                catch
                {
                }

                string text =
                    value as string;

                if (IsPlayerStorageMarker(text))
                {
                    return text;
                }

                if (depth < 5 &&
                    value != null &&
                    ShouldInspectForPlayerStorageMarker(
                        property.PropertyType,
                        property.Name))
                {
                    string nested =
                        FindPlayerStorageMarker(
                            value,
                            depth + 1,
                            visited);

                    if (!string.IsNullOrEmpty(nested))
                    {
                        return nested;
                    }
                }
            }

            FieldInfo[] fields;

            try
            {
                fields =
                    type.GetFields(flags);
            }
            catch
            {
                fields =
                    new FieldInfo[0];
            }

            for (int i = 0;
                 i < fields.Length;
                 i++)
            {
                FieldInfo field =
                    fields[i];

                object value = null;

                try
                {
                    value =
                        field.GetValue(current);
                }
                catch
                {
                }

                string text =
                    value as string;

                if (IsPlayerStorageMarker(text))
                {
                    return text;
                }

                if (depth < 5 &&
                    value != null &&
                    ShouldInspectForPlayerStorageMarker(
                        field.FieldType,
                        field.Name))
                {
                    string nested =
                        FindPlayerStorageMarker(
                            value,
                            depth + 1,
                            visited);

                    if (!string.IsNullOrEmpty(nested))
                    {
                        return nested;
                    }
                }
            }

            string[] methodNames =
            {
                "GetLootContainerName",
                "GetLootListName",
                "GetBlockName",
                "GetName"
            };

            for (int i = 0;
                 i < methodNames.Length;
                 i++)
            {
                MethodInfo method =
                    type.GetMethod(
                        methodNames[i],
                        flags,
                        null,
                        Type.EmptyTypes,
                        null);

                if (method == null ||
                    method.ReturnType != typeof(string))
                {
                    continue;
                }

                try
                {
                    string value =
                        method.Invoke(
                            current,
                            null) as string;

                    if (IsPlayerStorageMarker(value))
                    {
                        return value;
                    }
                }
                catch
                {
                }
            }

            type =
                type.BaseType;
        }

        return null;
    }

    private static bool ShouldInspectForPlayerStorageMarker(
        Type type,
        string memberName)
    {
        if (type == null ||
            type.IsPrimitive ||
            type.IsEnum ||
            type == typeof(string) ||
            type == typeof(Type) ||
            type == typeof(ItemStack) ||
            type == typeof(ItemStack[]))
        {
            return false;
        }

        string typeName =
            type.FullName ??
            type.Name;

        string name =
            memberName ??
            string.Empty;

        return
            typeof(LootContainer).IsAssignableFrom(type) ||
            typeof(ITileEntityLootable).IsAssignableFrom(type) ||
            typeName.IndexOf(
                "Loot",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
            typeName.IndexOf(
                "Storage",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
            typeName.IndexOf(
                "Container",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
            typeName.IndexOf(
                "TileEntity",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
            typeName.IndexOf(
                "Feature",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
            typeName.IndexOf(
                "Block",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
            typeName.IndexOf(
                "XUi",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf(
                "Loot",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf(
                "Storage",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf(
                "Container",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf(
                "Block",
                StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsPlayerStorageMarker(
        string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        if (PagedContainerNames.Contains(value))
        {
            return true;
        }

        string lower =
            value.ToLowerInvariant();

        // v0.7.0 global craftable official-storage blocks and category selectors.
        if (lower.StartsWith("jxgs_", StringComparison.Ordinal) ||
            lower.StartsWith("jxglobalstorage_", StringComparison.Ordinal))
        {
            return true;
        }

        // Confirmed original targets.
        if (lower.IndexOf("cntwoodwritablecrate") >= 0 ||
            lower.IndexOf("cntironwritablecrate") >= 0)
        {
            return true;
        }

        // Steel storage box.
        if (lower.IndexOf("steelwritablecrate") >= 0 ||
            lower.IndexOf("steelstoragebox") >= 0 ||
            (lower.IndexOf("steel") >= 0 &&
             (lower.IndexOf("storage") >= 0 ||
              lower.IndexOf("crate") >= 0 ||
              lower.IndexOf("chest") >= 0)))
        {
            return true;
        }

        // Refrigerator / freezer / commercial refrigerated display.
        if (lower.IndexOf("refrigerator") >= 0 ||
            lower.IndexOf("fridge") >= 0 ||
            lower.IndexOf("freezer") >= 0 ||
            lower.IndexOf("refrigerated") >= 0 ||
            lower.IndexOf("coldcase") >= 0 ||
            lower.IndexOf("cold_case") >= 0 ||
            lower.IndexOf("chillercase") >= 0 ||
            lower.IndexOf("chiller_case") >= 0 ||
            value.IndexOf("冰箱", StringComparison.Ordinal) >= 0 ||
            value.IndexOf("冷凍櫃", StringComparison.Ordinal) >= 0 ||
            value.IndexOf("冷藏櫃", StringComparison.Ordinal) >= 0 ||
            value.IndexOf("冷藏展示櫃", StringComparison.Ordinal) >= 0 ||
            lower.IndexOf("icemachine") >= 0 ||
            lower.IndexOf("ice_machine") >= 0 ||
            (lower.IndexOf("ice") >= 0 &&
             lower.IndexOf("machine") >= 0) ||
            value.IndexOf("製冰機", StringComparison.Ordinal) >= 0)
        {
            return true;
        }

        // Gun safe / weapon safe.
        if (lower.IndexOf("gunsafe") >= 0 ||
            lower.IndexOf("gun_safe") >= 0 ||
            lower.IndexOf("weaponsafe") >= 0 ||
            lower.IndexOf("weapon_safe") >= 0 ||
            (lower.IndexOf("gun") >= 0 &&
             lower.IndexOf("safe") >= 0))
        {
            return true;
        }

        // Portable cooler / cold-storage box.
        if (lower.IndexOf("cooler") >= 0 ||
            lower.IndexOf("icechest") >= 0 ||
            lower.IndexOf("ice_chest") >= 0 ||
            lower.IndexOf("coldstorage") >= 0 ||
            lower.IndexOf("cold_storage") >= 0)
        {
            return true;
        }

        // Cabinet / cupboard / locker families.
        // v0.4.0 only recognized names containing MetalCabinet or
        // MetalLocker. Green short cabinets commonly use a generic
        // Cabinet/Cupboard name without the word Metal.
        if (lower.IndexOf("cabinet") >= 0 ||
            lower.IndexOf("cupboard") >= 0 ||
            lower.IndexOf("locker") >= 0 ||
            lower.IndexOf("storagecab") >= 0 ||
            lower.IndexOf("storage_cab") >= 0 ||
            value.IndexOf("儲物櫃", StringComparison.Ordinal) >= 0 ||
            value.IndexOf("置物櫃", StringComparison.Ordinal) >= 0 ||
            value.IndexOf("櫥櫃", StringComparison.Ordinal) >= 0 ||
            value.IndexOf("矮櫃", StringComparison.Ordinal) >= 0)
        {
            return true;
        }

        return false;
    }

    private static void LogTargetOnce(
        XUiC_LootContainer controller,
        object backend,
        string targetMarker,
        ItemStack[] argumentSlots)
    {
        object keyObject =
            backend ??
            (object)controller;

        if (keyObject == null)
        {
            return;
        }

        int key =
            RuntimeHelpers.GetHashCode(
                keyObject);

        lock (TargetDiagnosticSync)
        {
            if (DiagnosedTargetObjects.Contains(key))
            {
                return;
            }

            DiagnosedTargetObjects.Add(key);
        }

        ItemStack[] backendSlots =
            ReadBackendSlots(backend);

        Log.Out(
            "[JXUniversalStorage][Target] " +
            "marker=" + targetMarker +
            ", controller=" +
            (controller == null
                ? "<null>"
                : controller.GetType().FullName) +
            ", backend=" +
            (backend == null
                ? "<null>"
                : backend.GetType().FullName) +
            ", argumentSlots=" +
            (argumentSlots == null
                ? -1
                : argumentSlots.Length) +
            ", backendSlots=" +
            (backendSlots == null
                ? -1
                : backendSlots.Length) +
            ".");
    }

    internal static bool IsPagedSelector(XUiC_TabSelector selector)
    {
        if (selector == null || selector.Tabs == null || selector.Tabs.Length != PageCount)
        {
            return false;
        }

        return selector.GetChildById("jxUniversalStoragePreviousPageButton") != null &&
               selector.GetChildById("jxUniversalStorageNextPageButton") != null;
    }

    internal static bool IsActiveBackend(object backend)
    {
        return Active && backend != null && object.ReferenceEquals(ActiveBackend, backend);
    }

    internal static ItemStack[] ResolveFullSlots(
        object backend,
        ItemStack[] visibleOrFullSlots)
    {
        if (visibleOrFullSlots != null &&
            visibleOrFullSlots.Length >= TotalSlots)
        {
            return EnsureFullArray(visibleOrFullSlots);
        }

        ItemStack[] backendSlots = ReadBackendSlots(backend);
        if (backendSlots != null && backendSlots.Length >= TotalSlots)
        {
            return EnsureFullArray(backendSlots);
        }

        DiagnoseBackendOnce(
            backend,
            visibleOrFullSlots == null ? -1 : visibleOrFullSlots.Length,
            backendSlots == null ? -1 : backendSlots.Length);

        return null;
    }

    internal static bool ShouldActivateFromSlots(
        object backend,
        ItemStack[] visibleOrFullSlots,
        out ItemStack[] resolvedFullSlots)
    {
        resolvedFullSlots = ResolveFullSlots(backend, visibleOrFullSlots);
        return resolvedFullSlots != null &&
               resolvedFullSlots.Length == TotalSlots;
    }

    internal static void ActivateFromSlots(
        object backend,
        XUiC_LootContainer grid,
        ItemStack[] fullSlots)
    {
        if (backend == null || grid == null || fullSlots == null)
        {
            return;
        }

        bool changedBackend =
            !Active ||
            ActiveBackend == null ||
            !object.ReferenceEquals(ActiveBackend, backend);

        if (changedBackend)
        {
            try
            {
                CommitVisiblePage();
            }
            catch
            {
            }

            Active = true;
            ActiveBackend = backend;
            ActiveGrid = grid;
            FullSlots = EnsureFullArray(fullSlots);
            CurrentPage = 0;
            ResetRenderCache();

            bool wroteFullBackend =
                WriteBackendSlots(
                    backend,
                    FullSlots);

            Log.Out(
                "[JXUniversalStorage][Paging] Direct player-storage activation: " +
                backend.GetType().FullName +
                ", slots=" + FullSlots.Length +
                ", occupied=" + CountOccupiedSlots(FullSlots) +
                ", writeFullBackend=" + wroteFullBackend +
                ", page=1/" + PageCount + ".");
        }
        else
        {
            ActiveGrid = grid;

            if (!Refreshing && fullSlots.Length == TotalSlots)
            {
                FullSlots = EnsureFullArray(fullSlots);
            }
        }

        ApplySelectorState();
    }

    internal static void DeactivateForOtherLoot(object backend)
    {
        if (!Active)
        {
            ApplySelectorState();
            return;
        }

        if (backend != null && object.ReferenceEquals(ActiveBackend, backend))
        {
            return;
        }

        Close();
    }

    internal static bool TryActivateFromLootController(
        XUiC_LootContainer controller,
        string trigger)
    {
        if (controller == null)
        {
            return false;
        }

        object backend =
            FindLootBackend(controller);

        if (backend == null)
        {
            DiagnoseLootControllerOnce(
                controller,
                trigger,
                "No ITileEntityLootable backend found.");

            return false;
        }

        ItemStack[] original =
            ReadBackendSlots(backend);

        if (original == null)
        {
            original =
                ReadControllerSlots(controller);
        }

        if (!IsTargetPlayerStorage(
                controller,
                backend,
                original))
        {
            if (Active &&
                ActiveBackend != null &&
                !object.ReferenceEquals(
                    ActiveBackend,
                    backend))
            {
                Close();
            }

            return false;
        }

        if (original == null)
        {
            DiagnoseLootControllerOnce(
                controller,
                trigger,
                "Writable player-storage backend found, but no ItemStack[] storage was readable.");

            return false;
        }

        if (Active &&
            ActiveBackend != null &&
            object.ReferenceEquals(
                ActiveBackend,
                backend))
        {
            ActiveGrid =
                controller;

            RemapControllers();
            ApplySelectorState();

            return true;
        }

        ItemStack[] expanded =
            EnsureFullArray(original);

        Active = true;
        ActiveBackend = backend;
        ActiveGrid = controller;
        CurrentPage = 0;
        FullSlots = expanded;
        ResetRenderCache();

        bool wroteExpanded =
            WriteBackendSlots(
                backend,
                FullSlots);

        ApplySelectorState();
        RenderVisiblePageDirect();

        Log.Out(
            "[JXUniversalStorage][Paging] Loot-window activation succeeded. " +
            "trigger=" + trigger +
            ", controller=" + controller.GetType().FullName +
            ", backend=" + backend.GetType().FullName +
            ", originalSlots=" + original.Length +
            ", finalSlots=" +
            (FullSlots == null
                ? 0
                : FullSlots.Length) +
            ", writeExpanded=" + wroteExpanded +
            ", page=1/" + PageCount +
            ".");

        return true;
    }

    private static object FindLootBackend(
        XUiC_LootContainer controller)
    {
        object direct = FindLootBackendRecursive(
            controller,
            0,
            new HashSet<int>());

        return direct;
    }

    private static object FindLootBackendRecursive(
        object current,
        int depth,
        HashSet<int> visited)
    {
        if (current == null || depth > 3)
        {
            return null;
        }

        ITileEntityLootable direct =
            current as ITileEntityLootable;

        if (direct != null)
        {
            return direct;
        }

        int key = RuntimeHelpers.GetHashCode(current);
        if (visited.Contains(key))
        {
            return null;
        }

        visited.Add(key);

        Type type = current.GetType();

        while (type != null && type != typeof(object))
        {
            BindingFlags flags =
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.DeclaredOnly;

            PropertyInfo[] properties;
            try
            {
                properties = type.GetProperties(flags);
            }
            catch
            {
                properties = new PropertyInfo[0];
            }

            for (int i = 0; i < properties.Length; i++)
            {
                PropertyInfo property = properties[i];

                if (property.GetIndexParameters().Length != 0)
                {
                    continue;
                }

                Type memberType = property.PropertyType;

                if (typeof(ITileEntityLootable).IsAssignableFrom(memberType))
                {
                    try
                    {
                        object value = property.GetValue(current, null);
                        if (value != null)
                        {
                            return value;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            FieldInfo[] fields;
            try
            {
                fields = type.GetFields(flags);
            }
            catch
            {
                fields = new FieldInfo[0];
            }

            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];

                if (typeof(ITileEntityLootable).IsAssignableFrom(field.FieldType))
                {
                    try
                    {
                        object value = field.GetValue(current);
                        if (value != null)
                        {
                            return value;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            if (depth < 3)
            {
                for (int i = 0; i < properties.Length; i++)
                {
                    PropertyInfo property = properties[i];

                    if (property.GetIndexParameters().Length != 0 ||
                        !ShouldInspectControllerMember(property.PropertyType))
                    {
                        continue;
                    }

                    try
                    {
                        object value = property.GetValue(current, null);
                        object found = FindLootBackendRecursive(
                            value,
                            depth + 1,
                            visited);

                        if (found != null)
                        {
                            return found;
                        }
                    }
                    catch
                    {
                    }
                }

                for (int i = 0; i < fields.Length; i++)
                {
                    FieldInfo field = fields[i];

                    if (!ShouldInspectControllerMember(field.FieldType))
                    {
                        continue;
                    }

                    try
                    {
                        object value = field.GetValue(current);
                        object found = FindLootBackendRecursive(
                            value,
                            depth + 1,
                            visited);

                        if (found != null)
                        {
                            return found;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            type = type.BaseType;
        }

        return null;
    }

    private static bool ShouldInspectControllerMember(Type type)
    {
        if (type == null ||
            type.IsPrimitive ||
            type.IsEnum ||
            type == typeof(string) ||
            type == typeof(Type) ||
            type == typeof(ItemStack) ||
            type == typeof(ItemStack[]))
        {
            return false;
        }

        string name = type.FullName ?? type.Name;

        return name.IndexOf("XUi", StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Loot", StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Container", StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Window", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static ItemStack[] ReadControllerSlots(
        XUiC_LootContainer controller)
    {
        if (controller == null)
        {
            return null;
        }

        try
        {
            Type type = controller.GetType();

            while (type != null && type != typeof(object))
            {
                BindingFlags flags =
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly;

                string[] methodNames =
                    new string[] { "GetSlots", "GetStacks", "GetItems" };

                for (int i = 0; i < methodNames.Length; i++)
                {
                    MethodInfo method =
                        type.GetMethod(
                            methodNames[i],
                            flags,
                            null,
                            Type.EmptyTypes,
                            null);

                    if (method != null &&
                        typeof(ItemStack[]).IsAssignableFrom(method.ReturnType))
                    {
                        ItemStack[] value =
                            method.Invoke(controller, null) as ItemStack[];

                        if (value != null)
                        {
                            return CloneFullArray(value);
                        }
                    }
                }

                FieldInfo[] fields = type.GetFields(flags);
                for (int i = 0; i < fields.Length; i++)
                {
                    if (typeof(ItemStack[]).IsAssignableFrom(fields[i].FieldType))
                    {
                        ItemStack[] value =
                            fields[i].GetValue(controller) as ItemStack[];

                        if (value != null)
                        {
                            return CloneFullArray(value);
                        }
                    }
                }

                type = type.BaseType;
            }
        }
        catch (Exception ex)
        {
            Log.Warning(
                "[JXUniversalStorage][Paging] Controller slot read failed: " +
                ex.Message);
        }

        return null;
    }

    internal static void RenderVisiblePageDirect()
    {
        if (!Active ||
            ActiveGrid == null ||
            ActiveGrid.itemControllers == null ||
            FullSlots == null)
        {
            return;
        }

        ItemStack[] protectedFull =
            CloneFullArray(
                FullSlots);

        string protectedBackendSignature =
            BuildPageSignature(
                protectedFull);

        int protectedBackendOccupied =
            CountOccupiedSlots(
                protectedFull);

        ItemStack[] page =
            CreateVisibleSlice();

        int occupied =
            CountOccupiedSlots(
                page);

        string signature =
            BuildPageSignature(
                page);

        if (object.ReferenceEquals(
                lastRenderedBackend,
                ActiveBackend) &&
            lastRenderedPage == CurrentPage &&
            lastRenderedSignature == signature &&
            lastRenderedOccupied == occupied)
        {
            ApplySelectorState();
            return;
        }

        Refreshing =
            true;

        try
        {
            // Keep all visible controls on local indices 0..89.
            RemapControllers();

            // SetStacks is allowed only as an internal grid refresh.
            // Native UpdateBackend and HandleSlotChangedEvent are
            // explicitly blocked by the v0.3.4 Harmony prefixes below.
            if (LootSetStacksMethod != null)
            {
                LootSetStacksMethod.Invoke(
                    ActiveGrid,
                    new object[] { page });
            }

            int count =
                Math.Min(
                    PageSize,
                    ActiveGrid.itemControllers.Length);

            for (int i = 0;
                 i < count;
                 i++)
            {
                XUiC_ItemStack controller =
                    ActiveGrid.itemControllers[i];

                if (controller == null)
                {
                    continue;
                }

                ItemStack stack =
                    i < page.Length && page[i] != null
                        ? page[i].Clone()
                        : ItemStack.Empty.Clone();

                // Set the local UI index before assigning the stack.
                // If the property setter emits an event, the event must
                // reference local slot 0..89 rather than a stale page index.
                controller.SlotNumber =
                    i;

                ForceControllerItemStack(
                    controller,
                    stack);
            }
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][Paging] Isolated page rendering failed: " +
                ex);
        }
        finally
        {
            // ForceSetItemStack/SetStacks can still mutate TEFeatureStorage
            // through an unobserved native callback. Compare the complete
            // 450-slot backend with the pre-render snapshot and restore the
            // snapshot before leaving the protected render section.
            ItemStack[] backendAfter =
                ReadBackendSlots(
                    ActiveBackend);

            string backendAfterSignature =
                backendAfter == null
                    ? "<null>"
                    : BuildPageSignature(
                        backendAfter);

            int backendAfterOccupied =
                backendAfter == null
                    ? -1
                    : CountOccupiedSlots(
                        backendAfter);

            bool backendChanged =
                backendAfter == null ||
                backendAfter.Length < TotalSlots ||
                backendAfterSignature != protectedBackendSignature ||
                backendAfterOccupied != protectedBackendOccupied;

            FullSlots =
                EnsureFullArray(
                    protectedFull);

            if (backendChanged)
            {
                bool restored =
                    WriteBackendSlots(
                        ActiveBackend,
                        protectedFull);

                if (restored)
                {
                    if (!loggedRenderMutationRestore)
                    {
                        loggedRenderMutationRestore =
                            true;

                        Log.Warning(
                            "[JXUniversalStorage][Safety] Native UI attempted to mutate storage during page rendering; protected 450-slot snapshot restored.");
                    }
                }
                else if (!warnedRenderMutationRestoreFailure)
                {
                    warnedRenderMutationRestoreFailure =
                        true;

                    Log.Error(
                        "[JXUniversalStorage][Safety] Failed to restore the protected 450-slot snapshot after page rendering.");
                }
            }

            Refreshing =
                false;
        }

        lastRenderedBackend =
            ActiveBackend;

        lastRenderedPage =
            CurrentPage;

        lastRenderedSignature =
            signature;

        lastRenderedOccupied =
            occupied;

        ApplySelectorState();

        Log.Out(
            "[JXUniversalStorage][Paging] Rendered page " +
            (CurrentPage + 1) + "/" + PageCount +
            ", occupied=" + occupied +
            ", protectedBackendOccupied=" +
            protectedBackendOccupied +
            ", signature=" + signature + ".");
    }

    private static void ForceControllerItemStack(
        XUiC_ItemStack controller,
        ItemStack stack)
    {
        if (controller == null)
        {
            return;
        }

        ItemStack value =
            stack == null
                ? ItemStack.Empty.Clone()
                : stack.Clone();

        bool assigned =
            false;

        try
        {
            // Prefer the property setter. ForceSetItemStack raises
            // HandleLootSlotChangedEvent while the loot controller is being
            // remapped and produced the NullReferenceException seen in the
            // user's v0.5.1 log.
            if (ControllerItemStackProperty != null &&
                ControllerItemStackProperty.CanWrite)
            {
                ControllerItemStackProperty.SetValue(
                    controller,
                    value,
                    null);

                assigned =
                    true;

                if (!loggedControllerSetter)
                {
                    loggedControllerSetter = true;

                    Log.Out(
                        "[JXUniversalStorage][Paging] Visible controller setter=ItemStack property.");
                }
            }
            else if (ControllerForceSetItemStackMethod != null)
            {
                ControllerForceSetItemStackMethod.Invoke(
                    controller,
                    new object[] { value });

                assigned =
                    true;

                if (!loggedControllerSetter)
                {
                    loggedControllerSetter = true;

                    Log.Out(
                        "[JXUniversalStorage][Paging] Visible controller fallback setter=" +
                        ControllerForceSetItemStackMethod.Name + ".");
                }
            }

            // Intentionally do not call ForceRefreshItemStack.
            // In V3.0.1(b4) it calls XUiC_LootContainer.HandleLootSlotChangedEvent
            // while the virtual page is being painted and can null/clear the
            // complete backend. The ItemStack property / ForceSetItemStack
            // assignment already refreshes the visible control.
        }
        catch (Exception ex)
        {
            if (!warnedControllerSetterMissing)
            {
                warnedControllerSetterMissing = true;

                Log.Warning(
                    "[JXUniversalStorage][Paging] Controller ItemStack assignment failed: " +
                    ex);
            }
        }

        if (!assigned &&
            !warnedControllerSetterMissing)
        {
            warnedControllerSetterMissing = true;

            Log.Warning(
                "[JXUniversalStorage][Paging] No writable XUiC_ItemStack setter was found.");
        }
    }

    private static string BuildPageSignature(
        ItemStack[] page)
    {
        if (page == null)
        {
            return "null";
        }

        unchecked
        {
            int hash =
                17;

            int occupied =
                0;

            for (int i = 0;
                 i < page.Length;
                 i++)
            {
                ItemStack stack =
                    page[i];

                if (GetStackCount(stack) <= 0)
                {
                    hash =
                        hash * 31 + i;

                    continue;
                }

                occupied++;

                string text =
                    stack.ToString() ??
                    string.Empty;

                hash =
                    hash * 31 + text.GetHashCode();

                hash =
                    hash * 31 + GetStackCount(stack);

                hash =
                    hash * 31 + i;
            }

            return
                occupied.ToString() +
                "-" +
                hash.ToString("X8");
        }
    }

    internal static ItemStack[] MergeVisibleUpdate(
        XUiC_LootContainer controller,
        ItemStack[] visible)
    {
        if (!Active ||
            controller == null ||
            controller != ActiveGrid ||
            visible == null)
        {
            return visible;
        }

        if (FullSlots == null)
        {
            FullSlots = EnsureFullArray(
                ReadBackendSlots(ActiveBackend));
        }

        ItemStack[] merged = EnsureFullArray(FullSlots);
        int start = Offset;
        int count = Math.Min(PageSize, visible.Length);

        for (int i = 0; i < count; i++)
        {
            int globalIndex = start + i;
            if (globalIndex >= merged.Length)
            {
                break;
            }

            ItemStack stack = visible[i];
            merged[globalIndex] =
                stack == null
                    ? ItemStack.Empty.Clone()
                    : stack.Clone();
        }

        FullSlots = EnsureFullArray(merged);
        return CloneFullArray(FullSlots);
    }

    private static void DiagnoseLootControllerOnce(
        XUiC_LootContainer controller,
        string trigger,
        string reason)
    {
        if (controller == null)
        {
            return;
        }

        int key = RuntimeHelpers.GetHashCode(controller);

        lock (LootControllerDiagnosticSync)
        {
            if (DiagnosedLootControllers.Contains(key))
            {
                return;
            }

            DiagnosedLootControllers.Add(key);
        }

        Log.Warning(
            "[JXUniversalStorage][Paging][LifecycleDiag] " +
            "trigger=" + trigger +
            ", controller=" + controller.GetType().FullName +
            ", reason=" + reason);

        try
        {
            Type type = controller.GetType();

            while (type != null && type != typeof(object))
            {
                BindingFlags flags =
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly;

                PropertyInfo[] properties = type.GetProperties(flags);
                for (int i = 0; i < properties.Length; i++)
                {
                    PropertyInfo property = properties[i];
                    string propertyType =
                        property.PropertyType.FullName ??
                        property.PropertyType.Name;

                    if (propertyType.IndexOf("Loot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        propertyType.IndexOf("Container", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        propertyType.IndexOf("ItemStack", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Log.Warning(
                            "[JXUniversalStorage][Paging][LifecycleDiag] property " +
                            type.FullName + "." + property.Name +
                            " : " + propertyType);
                    }
                }

                FieldInfo[] fields = type.GetFields(flags);
                for (int i = 0; i < fields.Length; i++)
                {
                    string fieldType =
                        fields[i].FieldType.FullName ??
                        fields[i].FieldType.Name;

                    if (fieldType.IndexOf("Loot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        fieldType.IndexOf("Container", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        fieldType.IndexOf("ItemStack", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Log.Warning(
                            "[JXUniversalStorage][Paging][LifecycleDiag] field " +
                            type.FullName + "." + fields[i].Name +
                            " : " + fieldType);
                    }
                }

                type = type.BaseType;
            }
        }
        catch
        {
        }
    }

    internal static void PrepareOpen(string originalContainerName, object backend)
    {
        CommitVisiblePage();

        Active = IsPagedContainerName(originalContainerName);
        ActiveBackend = Active ? backend : null;
        ActiveGrid = null;
        FullSlots = null;
        CurrentPage = 0;
        ResetRenderCache();

        if (Active)
        {
            FullSlots = EnsureFullArray(ReadBackendSlots(backend));
            NormalizeInitialOccupancy(backend);

            Log.Out(
                "[JXUniversalStorage][Paging] Opened " + originalContainerName +
                " with " + (FullSlots == null ? 0 : FullSlots.Length) +
                " backend slots and " + CountOccupiedSlots(FullSlots) +
                " occupied slots.");
        }

        ApplySelectorState();
    }

    internal static void FinishOpen()
    {
        if (!Active)
        {
            ApplySelectorState();
            return;
        }

        if (FullSlots == null)
        {
            FullSlots = EnsureFullArray(ReadBackendSlots(ActiveBackend));
        }

        ApplySelectorState();
        RefreshCurrentPage();
    }

    internal static void Close()
    {
        try
        {
            CommitVisiblePage();
        }
        catch (Exception ex)
        {
            Log.Warning("[JXUniversalStorage][Paging] Close commit failed: " + ex.Message);
        }

        Active = false;
        ActiveBackend = null;
        ActiveGrid = null;
        FullSlots = null;
        CurrentPage = 0;
        deferredRefreshVersion++;
        deferredRefreshRequestCount = 0;
        ResetRenderCache();
        ApplySelectorState();
    }

    private static void NormalizeInitialOccupancy(object backend)
    {
        if (backend == null || FullSlots == null)
        {
            return;
        }

        int backendKey = RuntimeHelpers.GetHashCode(backend);
        lock (OccupancySync)
        {
            if (OccupancyNormalizedBackends.Contains(backendKey))
            {
                return;
            }

            OccupancyNormalizedBackends.Add(backendKey);
        }

        int occupiedBefore = CountOccupiedSlots(FullSlots);
        if (occupiedBefore >= MinimumOccupiedSlots)
        {
            Log.Out(
                "[JXUniversalStorage][Occupancy] Already contains " +
                occupiedBefore + " occupied slots; no split required.");
            return;
        }

        // Stable per-container target in the requested 139-144 range.
        int positiveKey = backendKey == int.MinValue ? 0 : Math.Abs(backendKey);
        int target =
            MinimumOccupiedSlots +
            (positiveKey % (MaximumOccupiedSlots - MinimumOccupiedSlots + 1));

        int occupied = occupiedBefore;
        int splitOperations = 0;

        while (occupied < target)
        {
            int emptyIndex = FindFirstEmptySlot(FullSlots);
            int donorIndex = FindLargestSplittableStack(FullSlots);

            if (emptyIndex < 0 || donorIndex < 0)
            {
                break;
            }

            ItemStack donor = FullSlots[donorIndex];
            int donorCount = GetStackCount(donor);
            if (donor == null || donorCount <= 1)
            {
                break;
            }

            ItemStack splitStack = donor.Clone();
            if (!SetStackCount(splitStack, 1) ||
                !SetStackCount(donor, donorCount - 1))
            {
                Log.Warning(
                    "[JXUniversalStorage][Occupancy] Could not adjust ItemStack count. " +
                    "The crate remains usable without occupancy normalization.");
                break;
            }

            FullSlots[donorIndex] = donor;
            FullSlots[emptyIndex] = splitStack;
            occupied++;
            splitOperations++;
        }

        if (splitOperations > 0)
        {
            WriteBackendSlots(backend, FullSlots);
        }

        Log.Out(
            "[JXUniversalStorage][Occupancy] " +
            occupiedBefore + " -> " + occupied +
            " occupied slots; target=" + target +
            ", split operations=" + splitOperations +
            ". Total item quantity was preserved.");

        if (occupied < MinimumOccupiedSlots)
        {
            Log.Warning(
                "[JXUniversalStorage][Occupancy] Only " + occupied +
                " occupied slots were possible because the generated loot " +
                "did not contain enough splittable item quantity.");
        }
    }

    internal static int CountOccupiedSlots(ItemStack[] slots)
    {
        if (slots == null)
        {
            return 0;
        }

        int occupied = 0;
        int count = Math.Min(slots.Length, TotalSlots);

        for (int i = 0; i < count; i++)
        {
            if (GetStackCount(slots[i]) > 0)
            {
                occupied++;
            }
        }

        return occupied;
    }

    private static int FindFirstEmptySlot(ItemStack[] slots)
    {
        if (slots == null)
        {
            return -1;
        }

        int count = Math.Min(slots.Length, TotalSlots);
        for (int i = 0; i < count; i++)
        {
            if (GetStackCount(slots[i]) <= 0)
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindLargestSplittableStack(ItemStack[] slots)
    {
        if (slots == null)
        {
            return -1;
        }

        int bestIndex = -1;
        int bestCount = 1;
        int count = Math.Min(slots.Length, TotalSlots);

        for (int i = 0; i < count; i++)
        {
            int stackCount = GetStackCount(slots[i]);
            if (stackCount > bestCount)
            {
                bestCount = stackCount;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private static int GetStackCount(ItemStack stack)
    {
        if (stack == null)
        {
            return 0;
        }

        try
        {
            if (StackCountField != null)
            {
                object value = StackCountField.GetValue(stack);
                return value == null ? 0 : Convert.ToInt32(value);
            }

            if (StackCountProperty != null &&
                StackCountProperty.GetIndexParameters().Length == 0)
            {
                object value = StackCountProperty.GetValue(stack, null);
                return value == null ? 0 : Convert.ToInt32(value);
            }

            if (StackGetCountMethod != null)
            {
                object value = StackGetCountMethod.Invoke(stack, null);
                return value == null ? 0 : Convert.ToInt32(value);
            }
        }
        catch
        {
        }

        if (!warnedCountMemberMissing)
        {
            warnedCountMemberMissing = true;
            Log.Warning(
                "[JXUniversalStorage][Occupancy] Could not discover ItemStack quantity member. " +
                "Paging remains available, but 139-144 occupied-slot normalization is disabled.");
        }

        // Preserve normal looting if the game changes ItemStack internals.
        return 1;
    }

    private static bool SetStackCount(ItemStack stack, int count)
    {
        if (stack == null || count < 0)
        {
            return false;
        }

        try
        {
            if (StackCountField != null &&
                !StackCountField.IsInitOnly &&
                !StackCountField.IsLiteral)
            {
                StackCountField.SetValue(stack, count);
                return true;
            }

            if (StackCountProperty != null &&
                StackCountProperty.CanWrite &&
                StackCountProperty.GetIndexParameters().Length == 0)
            {
                StackCountProperty.SetValue(stack, count, null);
                return true;
            }

            if (StackSetCountMethod != null)
            {
                StackSetCountMethod.Invoke(stack, new object[] { count });
                return true;
            }
        }
        catch
        {
        }

        return false;
    }

    internal static ItemStack[] CloneFullArray(ItemStack[] source)
    {
        if (source == null)
        {
            return null;
        }

        ItemStack[] clone = new ItemStack[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            ItemStack stack = source[i];
            clone[i] = stack == null ? ItemStack.Empty.Clone() : stack.Clone();
        }

        return clone;
    }

    internal static ItemStack[] EnsureFullArray(ItemStack[] source)
    {
        ItemStack[] full = new ItemStack[TotalSlots];
        int copyCount = source == null ? 0 : Math.Min(source.Length, TotalSlots);

        for (int i = 0; i < TotalSlots; i++)
        {
            if (i < copyCount && source[i] != null)
            {
                full[i] = source[i].Clone();
            }
            else
            {
                full[i] = ItemStack.Empty.Clone();
            }
        }

        return full;
    }

    internal static ItemStack[] CreateVisibleSlice()
    {
        if (FullSlots == null)
        {
            FullSlots = EnsureFullArray(ReadBackendSlots(ActiveBackend));
        }

        ItemStack[] page = new ItemStack[PageSize];
        int start = Offset;

        for (int i = 0; i < PageSize; i++)
        {
            int globalIndex = start + i;
            page[i] =
                FullSlots != null &&
                globalIndex >= 0 &&
                globalIndex < FullSlots.Length &&
                FullSlots[globalIndex] != null
                    ? FullSlots[globalIndex].Clone()
                    : ItemStack.Empty.Clone();
        }

        return page;
    }

    internal static void CaptureFullArray(ItemStack[] source)
    {
        if (source == null)
        {
            return;
        }

        if (source.Length >= TotalSlots)
        {
            FullSlots = EnsureFullArray(source);
        }
    }

    internal static void RemapControllers()
    {
        try
        {
            XUiC_LootContainer grid =
                ActiveGrid;

            if (grid == null ||
                grid.itemControllers == null)
            {
                return;
            }

            if (!loggedVisibleControllerCount)
            {
                loggedVisibleControllerCount =
                    true;

                Log.Out(
                    "[JXUniversalStorage][Grid] " +
                    "requestedVisibleSlots=" + PageSize +
                    ", actualControllers=" +
                    grid.itemControllers.Length +
                    ", backendSlots=" + TotalSlots +
                    ".");

                Log.Out(
                    "[JXUniversalStorage][Capacity] Locked at 10x9=90 visible slots per page, " +
                    "5 pages, 450 total slots.");
            }

            int count =
                Math.Min(
                    PageSize,
                    grid.itemControllers.Length);

            for (int i = 0;
                 i < count;
                 i++)
            {
                XUiC_ItemStack controller =
                    grid.itemControllers[i];

                if (controller == null)
                {
                    continue;
                }

                // The screen always owns local indices 0..89.
                // BeginSlotChange translates local indices to the
                // active page's global 0..449 backend index.
                controller.SlotNumber =
                    i;
            }
        }
        catch (Exception ex)
        {
            Log.Warning(
                "[JXUniversalStorage][Paging] Local 90-slot remap failed: " +
                ex.Message);
        }
    }

    internal static bool IsHoldingItem()
    {
        XUiC_LootContainer grid = ActiveGrid;
        if (grid == null || grid.itemControllers == null)
        {
            return false;
        }

        for (int i = 0; i < grid.itemControllers.Length; i++)
        {
            XUiC_ItemStack controller = grid.itemControllers[i];
            if (controller != null && controller.IsHolding)
            {
                return true;
            }
        }

        return false;
    }

    internal static void ChangePage(XUiC_TabSelector selector, int direction)
    {
        if (!Active || !IsPagedSelector(selector) || IsHoldingItem())
        {
            return;
        }

        float now =
            Time.realtimeSinceStartup;

        if (now - lastPageSwitchTime < 0.08f)
        {
            return;
        }

        lastPageSwitchTime =
            now;

        ActiveSelector =
            selector;

        int next =
            CurrentPage + direction;

        if (next < 0)
        {
            next =
                PageCount - 1;
        }
        else if (next >= PageCount)
        {
            next =
                0;
        }

        // SetPage owns the entire page change. Do not move the native
        // selector first and then snapshot potentially stale UI slots.
        SetPage(
            next);
    }

    internal static void SetPage(int page)
    {
        if (!Active || ChangingPage)
        {
            return;
        }

        if (page < 0)
        {
            page =
                0;
        }
        else if (page >= PageCount)
        {
            page =
                PageCount - 1;
        }

        if (page == CurrentPage &&
            ActiveGrid != null)
        {
            RenderVisiblePageDirect();
            return;
        }

        ChangingPage =
            true;

        try
        {
            // FullSlots is the authoritative paging model. Do not read
            // the backend here: native UI rendering may be in flight and
            // a transient empty backend must never replace the model.
            int occupiedBefore =
                CountOccupiedSlots(
                    FullSlots);

            CurrentPage =
                page;

            if (ActiveSelector != null &&
                ActiveSelector.SelectedTabIndex != page)
            {
                ActiveSelector.SelectedTabIndex =
                    page;
            }

            ResetRenderCache();
            RefreshCurrentPage();

            Log.Out(
                "[JXUniversalStorage][Paging] Page " +
                (CurrentPage + 1) + "/" + PageCount +
                ", preservedBackendOccupied=" +
                occupiedBefore + ".");
        }
        finally
        {
            ChangingPage =
                false;
        }
    }

    internal static void RefreshCurrentPage()
    {
        if (!Active || ActiveGrid == null || ActiveBackend == null)
        {
            return;
        }

        RenderVisiblePageDirect();
    }

    internal static void CommitVisiblePage()
    {
        if (!Active ||
            ActiveBackend == null ||
            FullSlots == null)
        {
            return;
        }

        // FullSlots is the protected 450-slot model. Commit this model
        // outward; never import a transient UI-generated backend state.
        WriteBackendSlots(
            ActiveBackend,
            FullSlots);
    }

    private static bool TryMapVisibleSlot(
        int suppliedSlot,
        out int localIndex,
        out int globalIndex)
    {
        localIndex =
            -1;

        globalIndex =
            -1;

        int pageStart =
            Offset;

        // Some callbacks already provide the global slot number.
        if (suppliedSlot >= pageStart &&
            suppliedSlot < pageStart + PageSize)
        {
            globalIndex =
                suppliedSlot;

            localIndex =
                suppliedSlot - pageStart;

            return true;
        }

        // V3.0.1(b4) normally sends the visible local slot 0..89.
        if (suppliedSlot >= 0 &&
            suppliedSlot < PageSize)
        {
            localIndex =
                suppliedSlot;

            globalIndex =
                pageStart + suppliedSlot;

            return globalIndex >= 0 &&
                   globalIndex < TotalSlots;
        }

        return false;
    }

    private static string BuildSingleStackSignature(
        ItemStack stack)
    {
        if (stack == null ||
            GetStackCount(stack) <= 0)
        {
            return "<empty>";
        }

        return
            (stack.ToString() ?? string.Empty) +
            "|count=" +
            GetStackCount(stack);
    }

    internal static bool HandleDirectLootSlotChange(
        XUiC_LootContainer controller,
        int suppliedSlot,
        ItemStack changedStack,
        string sourceName)
    {
        if (!Active ||
            controller == null ||
            controller != ActiveGrid ||
            ActiveBackend == null)
        {
            return false;
        }

        // The exact loot event is owned by this pager while active.
        // Returning true means Harmony must suppress the vanilla handler.
        if (Refreshing)
        {
            return true;
        }

        int localIndex;
        int globalIndex;

        if (!TryMapVisibleSlot(
                suppliedSlot,
                out localIndex,
                out globalIndex))
        {
            Log.Error(
                "[JXUniversalStorage][SlotMap] Invalid visible slot " +
                suppliedSlot +
                " on page " +
                (CurrentPage + 1) + "/" +
                PageCount +
                "; vanilla write suppressed for safety.");

            return true;
        }

        ItemStack value =
            changedStack == null
                ? ItemStack.Empty.Clone()
                : changedStack.Clone();

        string valueSignature =
            BuildSingleStackSignature(
                value);

        int frame =
            Time.frameCount;

        if (frame == lastDirectSlotWriteFrame &&
            globalIndex == lastDirectSlotWriteGlobalIndex &&
            valueSignature == lastDirectSlotWriteSignature)
        {
            return true;
        }

        ItemStack[] full =
            EnsureFullArray(
                FullSlots ??
                ReadBackendSlots(
                    ActiveBackend));

        if (full == null ||
            globalIndex < 0 ||
            globalIndex >= full.Length)
        {
            Log.Error(
                "[JXUniversalStorage][SlotMap] Protected 450-slot model unavailable; vanilla write suppressed.");

            return true;
        }

        int countBefore =
            GetStackCount(
                full[globalIndex]);

        int countAfter =
            GetStackCount(
                value);

        ItemStack[] candidate =
            EnsureFullArray(
                full);

        candidate[globalIndex] =
            value;

        bool wrote =
            WriteBackendSlotsSilent(
                ActiveBackend,
                candidate);

        if (!wrote)
        {
            Log.Error(
                "[JXUniversalStorage][SlotMap] Direct backend write failed for global slot " +
                globalIndex +
                "; original snapshot retained.");

            return true;
        }

        FullSlots =
            EnsureFullArray(
                candidate);

        lastDirectSlotWriteFrame =
            frame;

        lastDirectSlotWriteGlobalIndex =
            globalIndex;

        lastDirectSlotWriteSignature =
            valueSignature;

        ResetRenderCache();
        RequestDeferredTileRefresh();

        if (!loggedExactPageSlotMapping ||
            CurrentPage > 0)
        {
            loggedExactPageSlotMapping =
                true;

            Log.Out(
                "[JXUniversalStorage][SlotMap] Exact page write: source=" +
                sourceName +
                ", page=" +
                (CurrentPage + 1) + "/" +
                PageCount +
                ", local=" +
                localIndex +
                ", global=" +
                globalIndex +
                ", countBefore=" +
                countBefore +
                ", countAfter=" +
                countAfter +
                ".");
        }

        return true;
    }

    internal static bool HandleDirectGridSlotChange(
        XUiC_ItemStackGrid grid,
        int suppliedSlot)
    {
        XUiC_LootContainer lootGrid =
            grid as XUiC_LootContainer;

        if (!Active ||
            lootGrid == null ||
            lootGrid != ActiveGrid)
        {
            return false;
        }

        if (Refreshing)
        {
            return true;
        }

        int localIndex;
        int globalIndex;

        if (!TryMapVisibleSlot(
                suppliedSlot,
                out localIndex,
                out globalIndex))
        {
            return true;
        }

        ItemStack changed =
            ItemStack.Empty.Clone();

        if (ActiveGrid.itemControllers != null &&
            localIndex >= 0 &&
            localIndex < ActiveGrid.itemControllers.Length)
        {
            XUiC_ItemStack controller =
                ActiveGrid.itemControllers[localIndex];

            if (controller != null &&
                controller.ItemStack != null)
            {
                changed =
                    controller.ItemStack.Clone();
            }
        }

        return HandleDirectLootSlotChange(
            lootGrid,
            suppliedSlot,
            changed,
            "XUiC_ItemStackGrid.HandleSlotChangedEvent");
    }

    internal static JXStorageLootSlotChangeState BeginSlotChange(
        XUiC_ItemStackGrid grid,
        ref int index)
    {
        JXStorageLootSlotChangeState state = new JXStorageLootSlotChangeState();

        XUiC_LootContainer lootGrid = grid as XUiC_LootContainer;
        if (Refreshing ||
            !Active ||
            lootGrid == null ||
            lootGrid != ActiveGrid)
        {
            return state;
        }

        int globalIndex = index;
        int localIndex = globalIndex - Offset;

        if (localIndex < 0 || localIndex >= PageSize)
        {
            if (index >= 0 && index < PageSize)
            {
                localIndex = index;
                globalIndex = Offset + localIndex;
            }
            else
            {
                return state;
            }
        }

        state.Active = true;
        state.GlobalIndex = globalIndex;
        state.LocalIndex = localIndex;
        state.FullBefore = EnsureFullArray(ReadBackendSlots(ActiveBackend));

        index = localIndex;
        return state;
    }

    internal static void EndSlotChange(JXStorageLootSlotChangeState state)
    {
        if (state == null || !state.Active || !Active || ActiveGrid == null)
        {
            return;
        }

        ItemStack[] full =
            state.FullBefore == null ? EnsureFullArray(FullSlots) : state.FullBefore;

        if (full == null ||
            state.GlobalIndex < 0 ||
            state.GlobalIndex >= full.Length ||
            ActiveGrid.itemControllers == null ||
            state.LocalIndex < 0 ||
            state.LocalIndex >= ActiveGrid.itemControllers.Length)
        {
            return;
        }

        XUiC_ItemStack controller = ActiveGrid.itemControllers[state.LocalIndex];
        ItemStack changed =
            controller == null ? ItemStack.Empty.Clone() : controller.ItemStack;

        full[state.GlobalIndex] =
            changed == null ? ItemStack.Empty.Clone() : changed.Clone();

        FullSlots = EnsureFullArray(full);
        WriteBackendSlots(ActiveBackend, FullSlots);
        RemapControllers();
    }

    private static bool loggedSafeTileRefresh;

    private static void ResetRenderCache()
    {
        lastRenderedBackend =
            null;

        lastRenderedPage =
            -1;

        lastRenderedSignature =
            null;

        lastRenderedOccupied =
            -1;
    }

    private static void RequestDeferredTileRefresh()
    {
        deferredRefreshVersion++;
        deferredRefreshRequestCount++;

        if (deferredRefreshRunning)
        {
            return;
        }

        GameManager gameManager =
            GameManager.Instance;

        if (gameManager == null)
        {
            return;
        }

        deferredRefreshRunning =
            true;

        gameManager.StartCoroutine(
            DeferredTileRefreshCoroutine());
    }

    private static IEnumerator DeferredTileRefreshCoroutine()
    {
        int observedVersion;

        do
        {
            observedVersion =
                deferredRefreshVersion;

            // Wait until the game's native sort/update burst has been quiet
            // for two complete frames.
            yield return null;
            yield return null;
        }
        while (observedVersion != deferredRefreshVersion);

        deferredRefreshRunning =
            false;

        int collapsedRequests =
            deferredRefreshRequestCount;

        deferredRefreshRequestCount =
            0;

        if (!Active ||
            ActiveBackend == null ||
            ActiveGrid == null)
        {
            yield break;
        }

        ItemStack[] latest =
            ReadBackendSlots(
                ActiveBackend);

        if (latest != null &&
            latest.Length >= TotalSlots)
        {
            FullSlots =
                EnsureFullArray(
                    latest);
        }
        else if (latest != null &&
                 latest.Length < TotalSlots &&
                 FullSlots == null)
        {
            FullSlots =
                EnsureFullArray(
                    latest);
        }

        ResetRenderCache();
        RenderVisiblePageDirect();

        if (collapsedRequests > 1)
        {
            Log.Out(
                "[JXUniversalStorage][Performance] Coalesced " +
                collapsedRequests +
                " tile notifications into one visible-page refresh.");
        }
    }

    internal static bool HandleTileEntityChanged(
        XUiC_LootContainer controller,
        ITileEntity tileEntity)
    {
        if (!Active ||
            controller == null ||
            controller != ActiveGrid ||
            ActiveBackend == null)
        {
            return false;
        }

        // During our own page rendering, always suppress the native refresh.
        // The native method assumes its UI/controller array is the same size
        // as the expanded storage backend and can throw IndexOutOfRangeException.
        if (Refreshing)
        {
            return true;
        }

        try
        {
            // Native sorting and stack merging may emit dozens or hundreds
            // of tile notifications. Never redraw 90 UI controllers here.
            // Collect the burst and perform one refresh after it settles.
            if (!globalSortInProgress)
            {
                RequestDeferredTileRefresh();
            }

            if (!loggedSafeTileRefresh)
            {
                loggedSafeTileRefresh = true;

                Log.Out(
                    "[JXUniversalStorage][Paging] " +
                    "Native OnTileEntityChanged coalesced safely for active " +
                    "supported universal storage; visibleControllers=" +
                    (ActiveGrid.itemControllers == null
                        ? -1
                        : ActiveGrid.itemControllers.Length) +
                    ", backendSlots=" + TotalSlots + ".");
            }

            return true;
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][Paging] Safe tile-entity refresh failed: " +
                ex);

            // Still skip the native method: it is the known out-of-range path.
            return true;
        }
    }

    private static bool IsOrganizerForActiveLootContainer(
        object organizer)
    {
        if (organizer == null ||
            ActiveGrid == null)
        {
            return false;
        }

        List<object> visited =
            new List<object>();

        object current =
            organizer;

        for (int depth = 0;
             depth < 16 &&
             current != null;
             depth++)
        {
            if (ContainsReference(
                    visited,
                    current))
            {
                break;
            }

            visited.Add(
                current);

            if (object.ReferenceEquals(
                    current,
                    ActiveGrid))
            {
                return true;
            }

            string typeName =
                current.GetType().Name ??
                string.Empty;

            if (typeName.IndexOf(
                    "LootContainer",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (typeName.IndexOf(
                    "BagContainer",
                    StringComparison.OrdinalIgnoreCase) >= 0 ||
                typeName.IndexOf(
                    "PlayerInventory",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            object related =
                FindRelatedOrganizerController(
                    current);

            if (related != null)
            {
                if (object.ReferenceEquals(
                        related,
                        ActiveGrid))
                {
                    return true;
                }

                string relatedTypeName =
                    related.GetType().Name ??
                    string.Empty;

                if (relatedTypeName.IndexOf(
                        "LootContainer",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }

                if (relatedTypeName.IndexOf(
                        "BagContainer",
                        StringComparison.OrdinalIgnoreCase) >= 0 ||
                    relatedTypeName.IndexOf(
                        "PlayerInventory",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return false;
                }
            }

            current =
                ReadParentController(
                    current);
        }

        // Never suppress an organizer we cannot prove belongs to the
        // active loot grid. Letting the game run natively is safer and
        // preserves the player's backpack organizer.
        return false;
    }

    private static bool ContainsReference(
        List<object> values,
        object candidate)
    {
        if (values == null ||
            candidate == null)
        {
            return false;
        }

        for (int i = 0;
             i < values.Count;
             i++)
        {
            if (object.ReferenceEquals(
                    values[i],
                    candidate))
            {
                return true;
            }
        }

        return false;
    }

    private static object ReadParentController(
        object controller)
    {
        return ReadNamedControllerMember(
            controller,
            new string[]
            {
                "parent",
                "Parent",
                "_parent",
                "parentController",
                "ParentController",
                "owner",
                "Owner"
            });
    }

    private static object FindRelatedOrganizerController(
        object organizer)
    {
        return ReadNamedControllerMember(
            organizer,
            new string[]
            {
                "container",
                "Container",
                "_container",
                "lootContainer",
                "LootContainer",
                "bagContainer",
                "BagContainer",
                "itemGrid",
                "ItemGrid",
                "grid",
                "Grid",
                "controller",
                "Controller",
                "xuiController",
                "XUiController",
                "owner",
                "Owner"
            });
    }

    private static object ReadNamedControllerMember(
        object target,
        string[] names)
    {
        if (target == null ||
            names == null)
        {
            return null;
        }

        BindingFlags flags =
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic;

        Type type =
            target.GetType();

        for (int i = 0;
             i < names.Length;
             i++)
        {
            try
            {
                FieldInfo field =
                    type.GetField(
                        names[i],
                        flags);

                if (field != null)
                {
                    object value =
                        field.GetValue(
                            target);

                    if (value != null)
                    {
                        return value;
                    }
                }

                PropertyInfo property =
                    type.GetProperty(
                        names[i],
                        flags);

                if (property != null &&
                    property.GetIndexParameters().Length == 0)
                {
                    object value =
                        property.GetValue(
                            target,
                            null);

                    if (value != null)
                    {
                        return value;
                    }
                }
            }
            catch
            {
            }
        }

        return null;
    }

    internal static bool TryHandleSortPressed(
        object instance,
        object[] args)
    {
        if (!Active ||
            ActiveGrid == null ||
            ActiveBackend == null ||
            instance == null)
        {
            return false;
        }

        bool isContainerStandardControls =
            instance is XUiC_ContainerStandardControls;

        if (!isContainerStandardControls)
        {
            return false;
        }

        if (!IsOrganizerForActiveLootContainer(
                instance))
        {
            if (!loggedBagOrganizerScope)
            {
                loggedBagOrganizerScope =
                    true;

                Log.Out(
                    "[JXUniversalStorage][SortScope] Non-loot organizer detected. " +
                    "Native backpack organizer is allowed to run unchanged.");
            }

            return false;
        }

        if (!loggedLootOrganizerScope)
        {
            loggedLootOrganizerScope =
                true;

            Log.Out(
                "[JXUniversalStorage][SortScope] Active loot-container organizer confirmed. " +
                "Only this organizer is redirected to the 450-slot official sort.");
        }

        bool pressed =
            true;

        if (args != null)
        {
            bool foundInteger =
                false;

            pressed =
                false;

            for (int i = 0;
                 i < args.Length;
                 i++)
            {
                if (args[i] is int)
                {
                    foundInteger =
                        true;

                    if ((int)args[i] != 0)
                    {
                        pressed =
                            true;
                    }
                }
            }

            if (!foundInteger)
            {
                pressed =
                    true;
            }
        }

        if (pressed &&
            Time.realtimeSinceStartup - lastGlobalSortTime > 0.50f)
        {
            lastGlobalSortTime =
                Time.realtimeSinceStartup;

            SortAllStorageSlots();
        }

        // Always suppress the native 90-slot sort while our storage is active.
        return true;
    }

    internal static void SortAllStorageSlots()
    {
        if (!Active ||
            ActiveBackend == null)
        {
            return;
        }

        globalSortInProgress =
            true;

        ItemStack[] before =
            null;

        try
        {
            before =
                EnsureFullArray(
                    FullSlots);

            if (before == null)
            {
                before =
                    EnsureFullArray(
                        ReadBackendSlots(
                            ActiveBackend));
            }

            if (before == null)
            {
                Log.Warning(
                    "[JXUniversalStorage][SafeSort] No protected 450-slot snapshot was available; sort cancelled.");
                return;
            }

            int occupiedBefore =
                CountOccupiedSlots(
                    before);

            long quantityBefore =
                CountTotalItemQuantity(
                    before);

            ItemStack[] sorted =
                null;

            bool officialSuccess =
                TryOfficialCombineAndSortStacks(
                    before,
                    out sorted);

            if (!officialSuccess ||
                sorted == null)
            {
                Log.Error(
                    "[JXUniversalStorage][OfficialSort] " +
                    "The exact game CombineAndSortStacks method failed. " +
                    "Storage was left unchanged.");

                return;
            }

            sorted =
                EnsureFullArray(
                    sorted);

            if (sorted == null ||
                !HaveEquivalentItemContent(
                    before,
                    sorted))
            {
                Log.Error(
                    "[JXUniversalStorage][SafeSort] Pre-write content validation failed; original storage left untouched.");
                return;
            }

            bool wroteSafely =
                WriteBackendSlotsSilent(
                    ActiveBackend,
                    sorted);

            if (!wroteSafely)
            {
                Log.Error(
                    "[JXUniversalStorage][SafeSort] Safe direct backend field was not found. Sort cancelled; no item was changed.");
                return;
            }

            ItemStack[] verify =
                EnsureFullArray(
                    ReadBackendSlots(
                        ActiveBackend));

            if (verify == null ||
                !HaveEquivalentItemContent(
                    before,
                    verify))
            {
                WriteBackendSlotsSilent(
                    ActiveBackend,
                    before);

                FullSlots =
                    EnsureFullArray(
                        before);

                Log.Error(
                    "[JXUniversalStorage][SafeSort] Post-write item-content verification failed; the complete pre-sort snapshot was restored.");
                return;
            }

            FullSlots =
                EnsureFullArray(
                    verify);

            int occupiedAfter =
                CountOccupiedSlots(
                    FullSlots);

            long quantityAfter =
                CountTotalItemQuantity(
                    FullSlots);

            CurrentPage =
                0;

            if (ActiveSelector != null)
            {
                ChangingPage =
                    true;

                try
                {
                    ActiveSelector.SelectedTabIndex =
                        0;
                }
                finally
                {
                    ChangingPage =
                        false;
                }
            }

            deferredRefreshVersion++;
            deferredRefreshRequestCount = 0;

            ResetRenderCache();
            RenderVisiblePageDirect();

            Log.Out(
                "[JXUniversalStorage][OfficialSort] Official 450-slot combine-and-sort completed. " +
                "method=StackSortUtil.CombineAndSortStacks" +
                ", sameItemStacksCombined=" + (occupiedAfter < occupiedBefore) +
                ", removedPartialStacks=" + Math.Max(0, occupiedBefore - occupiedAfter) +
                ", occupiedBefore=" + occupiedBefore +
                ", occupiedAfter=" + occupiedAfter +
                ", quantityBefore=" + quantityBefore +
                ", quantityAfter=" + quantityAfter +
                ", page=1/" + PageCount + ".");
        }
        catch (Exception ex)
        {
            if (before != null &&
                ActiveBackend != null)
            {
                WriteBackendSlotsSilent(
                    ActiveBackend,
                    before);

                FullSlots =
                    EnsureFullArray(
                        before);
            }

            Log.Error(
                "[JXUniversalStorage][SafeSort] Safe storage sort failed; pre-sort snapshot restored when possible: " +
                ex);
        }
        finally
        {
            globalSortInProgress =
                false;

            deferredRefreshVersion++;
            deferredRefreshRequestCount = 0;
        }
    }

    private static ItemStack[] SafeManagedSortWithoutMerging(
        ItemStack[] source)
    {
        if (source == null)
        {
            return null;
        }

        List<ItemStack> occupied =
            new List<ItemStack>();

        for (int i = 0;
             i < source.Length;
             i++)
        {
            ItemStack stack =
                source[i];

            if (GetStackCount(stack) <= 0)
            {
                continue;
            }

            occupied.Add(
                stack.Clone());
        }

        occupied.Sort(
            delegate(
                ItemStack left,
                ItemStack right)
            {
                string leftText =
                    left == null
                        ? string.Empty
                        : left.ToString() ?? string.Empty;

                string rightText =
                    right == null
                        ? string.Empty
                        : right.ToString() ?? string.Empty;

                return string.Compare(
                    leftText,
                    rightText,
                    StringComparison.OrdinalIgnoreCase);
            });

        ItemStack[] result =
            new ItemStack[TotalSlots];

        int writeIndex =
            0;

        for (int i = 0;
             i < occupied.Count &&
             writeIndex < result.Length;
             i++)
        {
            result[writeIndex++] =
                occupied[i].Clone();
        }

        while (writeIndex < result.Length)
        {
            result[writeIndex++] =
                ItemStack.Empty.Clone();
        }

        return result;
    }

    private static bool TryMergeCompatibleStacksUsingRuntimeLimits(
        ItemStack[] source,
        out ItemStack[] merged,
        out int mergedSourceStacks,
        out long mergedItemUnits)
    {
        merged =
            EnsureFullArray(
                source);

        mergedSourceStacks =
            0;

        mergedItemUnits =
            0L;

        if (merged == null)
        {
            return false;
        }

        try
        {
            for (int destinationIndex = 0;
                 destinationIndex < merged.Length;
                 destinationIndex++)
            {
                ItemStack destination =
                    merged[destinationIndex];

                int destinationCount =
                    GetStackCount(
                        destination);

                if (destination == null ||
                    destinationCount <= 0)
                {
                    continue;
                }

                int maxStack =
                    GetRuntimeMaxStackSize(
                        destination);

                if (maxStack <= destinationCount ||
                    maxStack <= 1)
                {
                    continue;
                }

                string destinationKey =
                    BuildNormalizedStackIdentity(
                        destination);

                if (string.IsNullOrEmpty(
                        destinationKey))
                {
                    continue;
                }

                for (int donorIndex = destinationIndex + 1;
                     donorIndex < merged.Length &&
                     destinationCount < maxStack;
                     donorIndex++)
                {
                    ItemStack donor =
                        merged[donorIndex];

                    int donorCount =
                        GetStackCount(
                            donor);

                    if (donor == null ||
                        donorCount <= 0)
                    {
                        continue;
                    }

                    string donorKey =
                        BuildNormalizedStackIdentity(
                            donor);

                    if (!string.Equals(
                            destinationKey,
                            donorKey,
                            StringComparison.Ordinal))
                    {
                        continue;
                    }

                    int freeSpace =
                        maxStack - destinationCount;

                    int transfer =
                        Math.Min(
                            freeSpace,
                            donorCount);

                    if (transfer <= 0)
                    {
                        continue;
                    }

                    int donorAfter =
                        donorCount - transfer;

                    int destinationAfter =
                        destinationCount + transfer;

                    if (!SetStackCount(
                            destination,
                            destinationAfter) ||
                        !SetStackCount(
                            donor,
                            donorAfter))
                    {
                        Log.Warning(
                            "[JXUniversalStorage][SafeSort] Runtime merge count update failed; " +
                            "the unmodified pre-sort snapshot will be retained.");

                        return false;
                    }

                    mergedItemUnits +=
                        transfer;

                    destinationCount =
                        destinationAfter;

                    merged[destinationIndex] =
                        destination;

                    if (donorAfter <= 0)
                    {
                        merged[donorIndex] =
                            ItemStack.Empty.Clone();

                        mergedSourceStacks++;
                    }
                    else
                    {
                        merged[donorIndex] =
                            donor;
                    }
                }
            }

            merged =
                CompactNonEmptyStacks(
                    merged);

            return true;
        }
        catch (Exception ex)
        {
            Log.Warning(
                "[JXUniversalStorage][SafeSort] Runtime stack consolidation failed: " +
                ex.Message);

            merged =
                EnsureFullArray(
                    source);

            mergedSourceStacks =
                0;

            mergedItemUnits =
                0L;

            return false;
        }
    }

    private static string BuildNormalizedStackIdentity(
        ItemStack stack)
    {
        if (stack == null ||
            GetStackCount(stack) <= 0)
        {
            return null;
        }

        ItemStack normalized =
            stack.Clone();

        if (!SetStackCount(
                normalized,
                1))
        {
            return null;
        }

        return normalized.ToString() ??
               string.Empty;
    }

    private static int GetRuntimeMaxStackSize(
        ItemStack stack)
    {
        if (stack == null)
        {
            return 1;
        }

        int value =
            ReadPositiveStackLimit(
                stack);

        if (value > 0)
        {
            return value;
        }

        object itemValue =
            ReadNamedMember(
                stack,
                new string[]
                {
                    "itemValue",
                    "ItemValue",
                    "value",
                    "Value"
                });

        value =
            ReadPositiveStackLimit(
                itemValue);

        if (value > 0)
        {
            return value;
        }

        object itemClass =
            ReadNamedMember(
                itemValue,
                new string[]
                {
                    "ItemClass",
                    "itemClass",
                    "Class",
                    "classInstance"
                });

        value =
            ReadPositiveStackLimit(
                itemClass);

        if (value > 0)
        {
            return value;
        }

        object resolvedItemClass =
            ResolveItemClassFromItemValue(
                itemValue);

        value =
            ReadPositiveStackLimit(
                resolvedItemClass);

        if (value > 0)
        {
            return value;
        }

        return Math.Max(
            1,
            GetStackCount(
                stack));
    }

    private static int ReadPositiveStackLimit(
        object target)
    {
        if (target == null)
        {
            return -1;
        }

        Type type =
            target.GetType();

        BindingFlags flags =
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic;

        string[] names =
            new string[]
            {
                "Stacknumber",
                "stacknumber",
                "StackNumber",
                "stackNumber",
                "MaxStackSize",
                "maxStackSize",
                "MaxStack",
                "maxStack",
                "StackSize",
                "stackSize",
                "GetMaxStackSize",
                "GetMaxStack",
                "GetStackSize"
            };

        for (int i = 0;
             i < names.Length;
             i++)
        {
            try
            {
                PropertyInfo property =
                    type.GetProperty(
                        names[i],
                        flags);

                if (property != null &&
                    property.GetIndexParameters().Length == 0)
                {
                    object raw =
                        property.GetValue(
                            target,
                            null);

                    int parsed;

                    if (TryConvertPositiveInt(
                            raw,
                            out parsed))
                    {
                        return parsed;
                    }
                }

                FieldInfo field =
                    type.GetField(
                        names[i],
                        flags);

                if (field != null)
                {
                    object raw =
                        field.GetValue(
                            target);

                    int parsed;

                    if (TryConvertPositiveInt(
                            raw,
                            out parsed))
                    {
                        return parsed;
                    }
                }

                MethodInfo method =
                    type.GetMethod(
                        names[i],
                        flags,
                        null,
                        Type.EmptyTypes,
                        null);

                if (method != null)
                {
                    object raw =
                        method.Invoke(
                            target,
                            null);

                    int parsed;

                    if (TryConvertPositiveInt(
                            raw,
                            out parsed))
                    {
                        return parsed;
                    }
                }
            }
            catch
            {
            }
        }

        return -1;
    }

    private static bool TryConvertPositiveInt(
        object raw,
        out int value)
    {
        value =
            -1;

        if (raw == null)
        {
            return false;
        }

        try
        {
            int parsed =
                Convert.ToInt32(
                    raw);

            if (parsed > 0)
            {
                value =
                    parsed;

                return true;
            }
        }
        catch
        {
        }

        return false;
    }

    private static object ReadNamedMember(
        object target,
        string[] names)
    {
        if (target == null ||
            names == null)
        {
            return null;
        }

        Type type =
            target.GetType();

        BindingFlags flags =
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic;

        for (int i = 0;
             i < names.Length;
             i++)
        {
            try
            {
                PropertyInfo property =
                    type.GetProperty(
                        names[i],
                        flags);

                if (property != null &&
                    property.GetIndexParameters().Length == 0)
                {
                    object value =
                        property.GetValue(
                            target,
                            null);

                    if (value != null)
                    {
                        return value;
                    }
                }

                FieldInfo field =
                    type.GetField(
                        names[i],
                        flags);

                if (field != null)
                {
                    object value =
                        field.GetValue(
                            target);

                    if (value != null)
                    {
                        return value;
                    }
                }
            }
            catch
            {
            }
        }

        return null;
    }

    private static object ResolveItemClassFromItemValue(
        object itemValue)
    {
        if (itemValue == null)
        {
            return null;
        }

        object typeValue =
            ReadNamedMember(
                itemValue,
                new string[]
                {
                    "type",
                    "Type",
                    "itemType",
                    "ItemType"
                });

        int itemType;

        if (!TryConvertNonNegativeInt(
                typeValue,
                out itemType))
        {
            return null;
        }

        try
        {
            Type itemClassType =
                typeof(ItemStack).Assembly.GetType(
                    "ItemClass");

            if (itemClassType == null)
            {
                return null;
            }

            BindingFlags flags =
                BindingFlags.Static |
                BindingFlags.Public |
                BindingFlags.NonPublic;

            string[] methodNames =
                new string[]
                {
                    "GetForId",
                    "GetItemClass",
                    "GetById"
                };

            for (int i = 0;
                 i < methodNames.Length;
                 i++)
            {
                MethodInfo method =
                    itemClassType.GetMethod(
                        methodNames[i],
                        flags,
                        null,
                        new Type[] { typeof(int) },
                        null);

                if (method == null)
                {
                    continue;
                }

                object result =
                    method.Invoke(
                        null,
                        new object[] { itemType });

                if (result != null)
                {
                    return result;
                }
            }
        }
        catch
        {
        }

        return null;
    }

    private static bool TryConvertNonNegativeInt(
        object raw,
        out int value)
    {
        value =
            -1;

        if (raw == null)
        {
            return false;
        }

        try
        {
            int parsed =
                Convert.ToInt32(
                    raw);

            if (parsed >= 0)
            {
                value =
                    parsed;

                return true;
            }
        }
        catch
        {
        }

        return false;
    }

    private static long CountTotalItemQuantity(
        ItemStack[] slots)
    {
        if (slots == null)
        {
            return 0L;
        }

        long total =
            0L;

        int count =
            Math.Min(
                slots.Length,
                TotalSlots);

        for (int i = 0;
             i < count;
             i++)
        {
            int stackCount =
                GetStackCount(
                    slots[i]);

            if (stackCount > 0)
            {
                total +=
                    stackCount;
            }
        }

        return total;
    }

    private static Dictionary<string, long> BuildItemContentFingerprint(
        ItemStack[] slots)
    {
        Dictionary<string, long> fingerprint =
            new Dictionary<string, long>(
                StringComparer.Ordinal);

        if (slots == null)
        {
            return fingerprint;
        }

        int count =
            Math.Min(
                slots.Length,
                TotalSlots);

        for (int i = 0;
             i < count;
             i++)
        {
            ItemStack stack =
                slots[i];

            int stackCount =
                GetStackCount(
                    stack);

            if (stack == null ||
                stackCount <= 0)
            {
                continue;
            }

            ItemStack identityStack =
                stack.Clone();

            // Normalize only the quantity. Quality, durability, mods,
            // metadata and the underlying ItemValue remain part of ToString().
            if (!SetStackCount(
                    identityStack,
                    1))
            {
                // Count adjustment is known to work on V3.0.1(b4), but use
                // a deterministic fallback rather than skipping validation.
                string fallback =
                    (stack.ToString() ?? string.Empty) +
                    "|originalCount=" +
                    stackCount;

                fingerprint[fallback] =
                    fingerprint.ContainsKey(fallback)
                        ? fingerprint[fallback] + stackCount
                        : stackCount;

                continue;
            }

            string key =
                identityStack.ToString() ??
                string.Empty;

            long existing;

            if (fingerprint.TryGetValue(
                    key,
                    out existing))
            {
                fingerprint[key] =
                    existing + stackCount;
            }
            else
            {
                fingerprint[key] =
                    stackCount;
            }
        }

        return fingerprint;
    }

    private static bool HaveEquivalentItemContent(
        ItemStack[] left,
        ItemStack[] right)
    {
        if (CountTotalItemQuantity(left) !=
            CountTotalItemQuantity(right))
        {
            return false;
        }

        Dictionary<string, long> leftFingerprint =
            BuildItemContentFingerprint(
                left);

        Dictionary<string, long> rightFingerprint =
            BuildItemContentFingerprint(
                right);

        if (leftFingerprint.Count !=
            rightFingerprint.Count)
        {
            return false;
        }

        foreach (KeyValuePair<string, long> pair in leftFingerprint)
        {
            long rightQuantity;

            if (!rightFingerprint.TryGetValue(
                    pair.Key,
                    out rightQuantity) ||
                rightQuantity != pair.Value)
            {
                return false;
            }
        }

        return true;
    }

    private static bool WriteBackendSlotsSilent(
        object backend,
        ItemStack[] slots)
    {
        if (backend == null ||
            slots == null)
        {
            return false;
        }

        try
        {
            Type type =
                backend.GetType();

            BindingFlags flags =
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic;

            ItemStack[] clone =
                EnsureFullArray(
                    slots);

            // TEFeatureStorage V3.0.1 exposes this backing field.
            // Direct field replacement avoids SetSlots/UpdateSlot and their
            // one-notification-per-slot behavior.
            string[] preferredFields =
                new string[]
                {
                    "itemsArr",
                    "_itemsArr",
                    "itemStacks",
                    "_itemStacks",
                    "slots",
                    "_slots"
                };

            for (int i = 0;
                 i < preferredFields.Length;
                 i++)
            {
                FieldInfo field =
                    type.GetField(
                        preferredFields[i],
                        flags);

                if (field == null ||
                    !typeof(ItemStack[]).IsAssignableFrom(
                        field.FieldType))
                {
                    continue;
                }

                field.SetValue(
                    backend,
                    clone);

                NotifyBackendModified(
                    backend);

                Log.Out(
                    "[JXUniversalStorage][SafeSort] Direct backend field=" +
                    field.Name + ".");

                return true;
            }

            // Do not fall back to SetSlots, SetItems, SetSlot or SetItem.
            // A cancelled sort is safer than deleting stored resources.
            return false;
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][SafeSort] Direct backend write failed: " +
                ex);

            return false;
        }
    }

    private static bool TryOfficialCombineAndSortStacks(
        ItemStack[] source,
        out ItemStack[] sorted)
    {
        sorted =
            null;

        if (source == null)
        {
            return false;
        }

        try
        {
            Assembly assembly =
                typeof(ItemStack).Assembly;

            Type sortType =
                assembly.GetType(
                    "StackSortUtil");

            Type packedBoolType =
                assembly.GetType(
                    "PackedBoolArray");

            if (sortType == null ||
                packedBoolType == null)
            {
                return false;
            }

            MethodInfo target =
                null;

            MethodInfo[] methods =
                sortType.GetMethods(
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            for (int i = 0;
                 i < methods.Length;
                 i++)
            {
                MethodInfo method =
                    methods[i];

                if (method == null ||
                    !method.Name.Equals(
                        "CombineAndSortStacks",
                        StringComparison.Ordinal) ||
                    method.ReturnType != typeof(ItemStack[]))
                {
                    continue;
                }

                ParameterInfo[] parameters =
                    method.GetParameters();

                if (parameters.Length == 3 &&
                    parameters[0].ParameterType == typeof(ItemStack[]) &&
                    parameters[1].ParameterType == typeof(int) &&
                    parameters[2].ParameterType == packedBoolType)
                {
                    target =
                        method;

                    break;
                }
            }

            if (target == null)
            {
                return false;
            }

            ItemStack[] clone =
                CloneFullArray(
                    source);

            object result =
                target.Invoke(
                    null,
                    new object[]
                    {
                        clone,
                        0,
                        null
                    });

            sorted =
                result as ItemStack[];

            if (sorted == null)
            {
                return false;
            }

            Log.Out(
                "[JXUniversalStorage][OfficialSort] Exact game method invoked: " +
                "StackSortUtil.CombineAndSortStacks(ItemStack[], startIndex=0, lockedSlots=null), " +
                "inputSlots=" + source.Length +
                ", outputSlots=" + sorted.Length + ".");

            return true;
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][OfficialSort] Exact game organizer failed: " +
                ex);

            sorted =
                null;

            return false;
        }
    }

    private static bool TryNativeStackSort(
        ItemStack[] source,
        out ItemStack[] sorted)
    {
        sorted =
            null;

        try
        {
            Type sortType =
                typeof(ItemStack).Assembly.GetType(
                    "StackSortUtil");

            if (sortType == null)
            {
                return false;
            }

            MethodInfo[] methods =
                sortType.GetMethods(
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            for (int i = 0;
                 i < methods.Length;
                 i++)
            {
                MethodInfo method =
                    methods[i];

                if (!method.Name.Equals(
                        "SortStacks",
                        StringComparison.Ordinal))
                {
                    continue;
                }

                ParameterInfo[] parameters =
                    method.GetParameters();

                object[] invokeArguments =
                    new object[parameters.Length];

                object mutableCollection =
                    null;

                bool supported =
                    true;

                for (int p = 0;
                     p < parameters.Length;
                     p++)
                {
                    Type parameterType =
                        parameters[p].ParameterType;

                    if (parameterType == typeof(ItemStack[]))
                    {
                        ItemStack[] clone =
                            CloneFullArray(
                                source);

                        invokeArguments[p] =
                            clone;

                        mutableCollection =
                            clone;
                    }
                    else if (typeof(IList<ItemStack>).IsAssignableFrom(
                                 parameterType))
                    {
                        List<ItemStack> list =
                            new List<ItemStack>();

                        for (int s = 0;
                             s < source.Length;
                             s++)
                        {
                            list.Add(
                                source[s] == null
                                    ? ItemStack.Empty.Clone()
                                    : source[s].Clone());
                        }

                        invokeArguments[p] =
                            list;

                        mutableCollection =
                            list;
                    }
                    else if (parameterType == typeof(bool))
                    {
                        invokeArguments[p] =
                            true;
                    }
                    else if (parameterType == typeof(int))
                    {
                        string parameterName =
                            parameters[p].Name ??
                            string.Empty;

                        if (parameterName.IndexOf(
                                "count",
                                StringComparison.OrdinalIgnoreCase) >= 0 ||
                            parameterName.IndexOf(
                                "length",
                                StringComparison.OrdinalIgnoreCase) >= 0 ||
                            parameterName.IndexOf(
                                "end",
                                StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            invokeArguments[p] =
                                source.Length;
                        }
                        else
                        {
                            invokeArguments[p] =
                                0;
                        }
                    }
                    else if (parameters[p].HasDefaultValue)
                    {
                        invokeArguments[p] =
                            parameters[p].DefaultValue;
                    }
                    else if (parameterType.IsEnum)
                    {
                        invokeArguments[p] =
                            Activator.CreateInstance(
                                parameterType);
                    }
                    else
                    {
                        supported =
                            false;

                        break;
                    }
                }

                if (!supported ||
                    mutableCollection == null)
                {
                    continue;
                }

                object result =
                    method.Invoke(
                        null,
                        invokeArguments);

                ItemStack[] extracted =
                    ExtractStackCollection(
                        result);

                if (extracted == null)
                {
                    extracted =
                        ExtractStackCollection(
                            mutableCollection);
                }

                if (extracted == null)
                {
                    continue;
                }

                sorted =
                    EnsureFullArray(
                        extracted);

                Log.Out(
                    "[JXUniversalStorage][SafeSort] Native StackSortUtil method=" +
                    method.ToString() + ".");

                return true;
            }
        }
        catch (Exception ex)
        {
            Log.Warning(
                "[JXUniversalStorage][Sort] Native StackSortUtil failed: " +
                ex.Message);
        }

        return false;
    }

    private static ItemStack[] ExtractStackCollection(
        object value)
    {
        ItemStack[] array =
            value as ItemStack[];

        if (array != null)
        {
            return CloneFullArray(
                array);
        }

        IEnumerable<ItemStack> enumerable =
            value as IEnumerable<ItemStack>;

        if (enumerable == null)
        {
            return null;
        }

        List<ItemStack> list =
            new List<ItemStack>();

        foreach (ItemStack stack in enumerable)
        {
            list.Add(
                stack == null
                    ? ItemStack.Empty.Clone()
                    : stack.Clone());
        }

        return list.ToArray();
    }

    private static ItemStack[] CompactNonEmptyStacks(
        ItemStack[] source)
    {
        ItemStack[] result =
            new ItemStack[TotalSlots];

        int writeIndex =
            0;

        for (int i = 0;
             i < source.Length &&
             writeIndex < result.Length;
             i++)
        {
            ItemStack stack =
                source[i];

            if (GetStackCount(stack) <= 0)
            {
                continue;
            }

            result[writeIndex++] =
                stack.Clone();
        }

        while (writeIndex < result.Length)
        {
            result[writeIndex++] =
                ItemStack.Empty.Clone();
        }

        Log.Warning(
            "[JXUniversalStorage][Sort] Native stack merge was unavailable; " +
            "fallback compacted non-empty stacks without changing counts.");

        return result;
    }

    internal static void DiagnoseBackendOnce(
        object backend,
        int argumentLength,
        int resolvedLength)
    {
        if (backend == null)
        {
            Log.Warning(
                "[JXUniversalStorage][Paging][Diag] SetSlots received no loot backend. " +
                "Argument array length=" + argumentLength + ".");
            return;
        }

        int key = RuntimeHelpers.GetHashCode(backend);
        lock (DiagnosticSync)
        {
            if (DiagnosedBackends.Contains(key))
            {
                return;
            }

            DiagnosedBackends.Add(key);
        }

        Type type = backend.GetType();
        Log.Warning(
            "[JXUniversalStorage][Paging][Diag] Paging not activated. Backend=" +
            type.FullName +
            ", argument slots=" + argumentLength +
            ", resolved backend slots=" + resolvedLength + ".");

        try
        {
            BindingFlags flags =
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic;

            PropertyInfo[] properties = type.GetProperties(flags);
            for (int i = 0; i < properties.Length; i++)
            {
                PropertyInfo property = properties[i];
                if (property.GetIndexParameters().Length != 0)
                {
                    continue;
                }

                if (typeof(ItemStack[]).IsAssignableFrom(property.PropertyType))
                {
                    int length = -1;
                    try
                    {
                        ItemStack[] value =
                            property.GetValue(backend, null) as ItemStack[];
                        length = value == null ? -1 : value.Length;
                    }
                    catch
                    {
                    }

                    Log.Warning(
                        "[JXUniversalStorage][Paging][Diag] ItemStack[] property " +
                        property.Name + " length=" + length + ".");
                }
            }

            FieldInfo[] fields = type.GetFields(flags);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];

                if (typeof(ItemStack[]).IsAssignableFrom(field.FieldType))
                {
                    int length = -1;
                    try
                    {
                        ItemStack[] value =
                            field.GetValue(backend) as ItemStack[];
                        length = value == null ? -1 : value.Length;
                    }
                    catch
                    {
                    }

                    Log.Warning(
                        "[JXUniversalStorage][Paging][Diag] ItemStack[] field " +
                        field.Name + " length=" + length + ".");
                }
            }

            MethodInfo[] methods = type.GetMethods(flags);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method.GetParameters().Length == 0 &&
                    typeof(ItemStack[]).IsAssignableFrom(method.ReturnType))
                {
                    Log.Warning(
                        "[JXUniversalStorage][Paging][Diag] ItemStack[] method " +
                        method.Name + "().");
                }
            }
        }
        catch (Exception ex)
        {
            Log.Warning(
                "[JXUniversalStorage][Paging][Diag] Backend inspection failed: " +
                ex.Message);
        }
    }

    internal static ItemStack[] ReadBackendSlots(object backend)
    {
        if (backend == null)
        {
            return null;
        }

        try
        {
            Type type = backend.GetType();
            BindingFlags flags =
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            string[] methodNames =
                new string[] { "GetSlots", "GetItems", "GetItemStacks" };

            for (int i = 0; i < methodNames.Length; i++)
            {
                MethodInfo method =
                    type.GetMethod(
                        methodNames[i],
                        flags,
                        null,
                        Type.EmptyTypes,
                        null);

                if (method != null && typeof(ItemStack[]).IsAssignableFrom(method.ReturnType))
                {
                    ItemStack[] result = method.Invoke(backend, null) as ItemStack[];
                    if (result != null)
                    {
                        return CloneFullArray(result);
                    }
                }
            }

            string[] memberNames =
                new string[] { "Items", "items", "Slots", "slots", "itemStacks" };

            for (int i = 0; i < memberNames.Length; i++)
            {
                PropertyInfo property = type.GetProperty(memberNames[i], flags);
                if (property != null &&
                    property.GetIndexParameters().Length == 0 &&
                    typeof(ItemStack[]).IsAssignableFrom(property.PropertyType))
                {
                    ItemStack[] result = property.GetValue(backend, null) as ItemStack[];
                    if (result != null)
                    {
                        return CloneFullArray(result);
                    }
                }

                FieldInfo field = type.GetField(memberNames[i], flags);
                if (field != null && typeof(ItemStack[]).IsAssignableFrom(field.FieldType))
                {
                    ItemStack[] result = field.GetValue(backend) as ItemStack[];
                    if (result != null)
                    {
                        return CloneFullArray(result);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            if (!warnedReadFailure)
            {
                warnedReadFailure = true;
                Log.Warning("[JXUniversalStorage][Paging] Backend read failed: " + ex);
            }
        }

        return FullSlots == null ? null : CloneFullArray(FullSlots);
    }

    internal static bool WriteBackendSlots(object backend, ItemStack[] slots)
    {
        if (backend == null ||
            slots == null)
        {
            return false;
        }

        // Never call TEFeatureStorage.SetSlots / SetItem for a 450-slot
        // virtual container. Those APIs emit one change notification per
        // slot and can replay an obsolete 90-slot UI page over the backend.
        //
        // All paging writes now use the same direct backing-field path as
        // SafeSort. If the field cannot be found, cancel the write rather
        // than risk deleting stored resources.
        bool wrote =
            WriteBackendSlotsSilent(
                backend,
                slots);

        if (!wrote &&
            !warnedWriteFailure)
        {
            warnedWriteFailure =
                true;

            Log.Error(
                "[JXUniversalStorage][Safety] Safe direct backend write was unavailable on " +
                backend.GetType().FullName +
                ". The write was cancelled.");
        }

        return wrote;
    }

    private static void NotifyBackendModified(object backend)
    {
        if (backend == null)
        {
            return;
        }

        try
        {
            Type type = backend.GetType();
            BindingFlags flags =
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            string[] names =
                new string[] { "SetModified", "setModified", "SetDirty", "MarkModified" };

            for (int i = 0; i < names.Length; i++)
            {
                MethodInfo[] methods = type.GetMethods(flags);
                for (int m = 0; m < methods.Length; m++)
                {
                    MethodInfo method = methods[m];
                    if (method.Name != names[i])
                    {
                        continue;
                    }

                    ParameterInfo[] pars = method.GetParameters();
                    if (pars.Length == 0)
                    {
                        method.Invoke(backend, null);
                        return;
                    }

                    if (pars.Length == 1 && pars[0].ParameterType == typeof(bool))
                    {
                        method.Invoke(backend, new object[] { true });
                        return;
                    }
                }
            }
        }
        catch
        {
            // The vanilla slot change path still performs its normal notification.
        }
    }

    internal static void ApplySelectorState()
    {
        XUiC_TabSelector selector = ActiveSelector;
        if (selector == null)
        {
            return;
        }

        SetControllerVisible(selector, Active);

        if (Active)
        {
            ChangingPage = true;
            try
            {
                selector.SelectedTabIndex = CurrentPage;
            }
            finally
            {
                ChangingPage = false;
            }

            KeepNativeSortButtonEnabled();
        }
    }

    private static void KeepNativeSortButtonEnabled()
    {
        if (!Active ||
            ActiveGrid == null)
        {
            return;
        }

        try
        {
            XUiController nativeSort =
                ActiveGrid.GetChildById("btnSort") ??
                ActiveGrid.GetChildById("sortButton") ??
                ActiveGrid.GetChildById("buttonSort");

            if (nativeSort == null)
            {
                BindingFlags flags =
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic;

                string[] memberNames =
                    new string[]
                    {
                        "btnSort",
                        "sortButton",
                        "buttonSort"
                    };

                Type type =
                    ActiveGrid.GetType();

                for (int i = 0;
                     i < memberNames.Length &&
                     nativeSort == null;
                     i++)
                {
                    FieldInfo field =
                        type.GetField(
                            memberNames[i],
                            flags);

                    if (field != null)
                    {
                        nativeSort =
                            field.GetValue(
                                ActiveGrid)
                            as XUiController;
                    }

                    if (nativeSort != null)
                    {
                        break;
                    }

                    PropertyInfo property =
                        type.GetProperty(
                            memberNames[i],
                            flags);

                    if (property != null &&
                        property.GetIndexParameters().Length == 0)
                    {
                        nativeSort =
                            property.GetValue(
                                ActiveGrid,
                                null)
                            as XUiController;
                    }
                }
            }

            SetControllerEnabled(
                nativeSort,
                true);
        }
        catch
        {
        }
    }

    private static void SetControllerEnabled(
        XUiController controller,
        bool enabled)
    {
        if (controller == null)
        {
            return;
        }

        object[] targets =
            controller.viewComponent == null
                ? new object[] { controller }
                : new object[] { controller, controller.viewComponent };

        BindingFlags flags =
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic;

        string[] names =
            new string[]
            {
                "Enabled",
                "IsEnabled",
                "enabled",
                "isEnabled"
            };

        for (int t = 0;
             t < targets.Length;
             t++)
        {
            object target =
                targets[t];

            if (target == null)
            {
                continue;
            }

            Type type =
                target.GetType();

            for (int i = 0;
                 i < names.Length;
                 i++)
            {
                PropertyInfo property =
                    type.GetProperty(
                        names[i],
                        flags);

                if (property != null &&
                    property.CanWrite &&
                    property.PropertyType == typeof(bool) &&
                    property.GetIndexParameters().Length == 0)
                {
                    property.SetValue(
                        target,
                        enabled,
                        null);

                    return;
                }

                FieldInfo field =
                    type.GetField(
                        names[i],
                        flags);

                if (field != null &&
                    !field.IsInitOnly &&
                    field.FieldType == typeof(bool))
                {
                    field.SetValue(
                        target,
                        enabled);

                    return;
                }
            }

            MethodInfo method =
                type.GetMethod(
                    "SetEnabled",
                    flags,
                    null,
                    new Type[] { typeof(bool) },
                    null);

            if (method != null)
            {
                method.Invoke(
                    target,
                    new object[] { enabled });

                return;
            }
        }
    }

    private static void SetControllerVisible(XUiController controller, bool visible)
    {
        if (controller == null || controller.viewComponent == null)
        {
            return;
        }

        try
        {
            object view = controller.viewComponent;
            Type type = view.GetType();
            BindingFlags flags =
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            string[] propertyNames =
                new string[] { "IsVisible", "Visible", "isVisible", "visible" };

            for (int i = 0; i < propertyNames.Length; i++)
            {
                PropertyInfo property = type.GetProperty(propertyNames[i], flags);
                if (property != null &&
                    property.CanWrite &&
                    property.PropertyType == typeof(bool) &&
                    property.GetIndexParameters().Length == 0)
                {
                    property.SetValue(view, visible, null);
                    return;
                }

                FieldInfo field = type.GetField(propertyNames[i], flags);
                if (field != null &&
                    !field.IsInitOnly &&
                    field.FieldType == typeof(bool))
                {
                    field.SetValue(view, visible);
                    return;
                }
            }

            string[] boolMethods =
                new string[] { "SetVisible", "Show", "SetActive", "SetEnabled" };

            for (int i = 0; i < boolMethods.Length; i++)
            {
                MethodInfo method =
                    type.GetMethod(
                        boolMethods[i],
                        flags,
                        null,
                        new Type[] { typeof(bool) },
                        null);

                if (method != null)
                {
                    method.Invoke(view, new object[] { visible });
                    return;
                }
            }

            MethodInfo noArg =
                type.GetMethod(
                    visible ? "Show" : "Hide",
                    flags,
                    null,
                    Type.EmptyTypes,
                    null);

            if (noArg != null)
            {
                noArg.Invoke(view, null);
                return;
            }

            object gameObject = null;
            PropertyInfo goProperty = type.GetProperty("GameObject", flags) ??
                                      type.GetProperty("gameObject", flags);
            if (goProperty != null && goProperty.GetIndexParameters().Length == 0)
            {
                gameObject = goProperty.GetValue(view, null);
            }

            if (gameObject == null)
            {
                FieldInfo goField = type.GetField("GameObject", flags) ??
                                    type.GetField("gameObject", flags);
                if (goField != null)
                {
                    gameObject = goField.GetValue(view);
                }
            }

            if (gameObject != null)
            {
                MethodInfo setActive =
                    gameObject.GetType().GetMethod(
                        "SetActive",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic,
                        null,
                        new Type[] { typeof(bool) },
                        null);

                if (setActive != null)
                {
                    setActive.Invoke(gameObject, new object[] { visible });
                    return;
                }
            }

            if (!warnedPagerVisibility)
            {
                warnedPagerVisibility = true;
                Log.Warning(
                    "[JXUniversalStorage][Paging] Could not find a pager visibility API on " +
                    type.FullName + ".");
            }
        }
        catch (Exception ex)
        {
            if (!warnedPagerVisibility)
            {
                warnedPagerVisibility = true;
                Log.Warning(
                    "[JXUniversalStorage][Paging] Pager visibility failed: " +
                    ex.Message);
            }
        }
    }
}

internal static class JXStorageLootLifecycleRuntimePatch
{
    private static bool installed;
    private static readonly HashSet<MethodBase> Patched =
        new HashSet<MethodBase>();

    internal static void Install(Harmony harmony)
    {
        if (installed)
        {
            return;
        }

        List<MethodBase> targets = FindTargets();

        MethodInfo postfix =
            typeof(JXStorageLootLifecycleRuntimePatch).GetMethod(
                "Postfix",
                BindingFlags.Static | BindingFlags.NonPublic);

        for (int i = 0; i < targets.Count; i++)
        {
            MethodBase target = targets[i];

            try
            {
                PatchProcessor processor =
                    new PatchProcessor(harmony, target);

                processor.AddPostfix(new HarmonyMethod(postfix));
                processor.Patch();

                Patched.Add(target);

                Log.Out(
                    "[JXUniversalStorage][Paging] Lifecycle patch installed on: " +
                    DescribeMethod(target));
            }
            catch (Exception ex)
            {
                Log.Error(
                    "[JXUniversalStorage][Paging] Lifecycle patch failed on " +
                    DescribeMethod(target) + ": " + ex);
            }
        }

        installed = Patched.Count > 0;

        Log.Out(
            "[JXUniversalStorage][Paging] Lifecycle scan complete. " +
            "targets=" + targets.Count +
            ", patched=" + Patched.Count + ".");
    }

    private static List<MethodBase> FindTargets()
    {
        List<MethodBase> result =
            new List<MethodBase>();

        Type baseType = typeof(XUiC_LootContainer);
        Type[] types;

        try
        {
            types = baseType.Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = ex.Types ?? new Type[0];
        }
        catch
        {
            types = new Type[0];
        }

        string[] names =
            new string[]
            {
                "OnOpen"
            };

        for (int t = 0; t < types.Length; t++)
        {
            Type type = types[t];

            if (type == null ||
                !baseType.IsAssignableFrom(type))
            {
                continue;
            }

            MethodInfo[] methods;

            try
            {
                methods =
                    type.GetMethods(
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic |
                        BindingFlags.DeclaredOnly);
            }
            catch
            {
                methods = new MethodInfo[0];
            }

            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];

                if (method == null ||
                    method.IsStatic ||
                    method.IsAbstract ||
                    method.ContainsGenericParameters)
                {
                    continue;
                }

                bool nameMatches = false;

                for (int n = 0; n < names.Length; n++)
                {
                    if (method.Name.Equals(
                            names[n],
                            StringComparison.OrdinalIgnoreCase))
                    {
                        nameMatches = true;
                        break;
                    }
                }

                if (nameMatches &&
                    !result.Contains(method))
                {
                    result.Add(method);
                }
            }
        }

        return result;
    }

    private static void Postfix(
        object __instance,
        MethodBase __originalMethod)
    {
        try
        {
            XUiC_LootContainer controller =
                __instance as XUiC_LootContainer;

            if (controller == null)
            {
                return;
            }

            string trigger =
                __originalMethod == null
                    ? "<unknown>"
                    : __originalMethod.DeclaringType.FullName +
                      "." +
                      __originalMethod.Name;

            JXStorageLootState.TryActivateFromLootController(
                controller,
                trigger);
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][Paging] Lifecycle postfix failed: " +
                ex);
        }
    }

    private static string DescribeMethod(
        MethodBase method)
    {
        if (method == null)
        {
            return "<null>";
        }

        ParameterInfo[] parameters =
            method.GetParameters();

        string[] labels =
            new string[parameters.Length];

        for (int i = 0; i < parameters.Length; i++)
        {
            labels[i] =
                parameters[i].ParameterType.FullName +
                " " +
                parameters[i].Name;
        }

        return
            method.DeclaringType.FullName +
            "." +
            method.Name +
            "(" +
            string.Join(", ", labels) +
            ")";
    }
}

internal static class JXStorageLootSetSlotsRuntimePatch
{
    private sealed class PagingCallState
    {
        internal bool Active;
        internal ITileEntityLootable Backend;
        internal XUiC_LootContainer LootController;
    }

    private static bool installed;

    private static readonly HashSet<MethodBase> PatchedMethods =
        new HashSet<MethodBase>();

    private static readonly HashSet<string> ObservedCalls =
        new HashSet<string>(StringComparer.Ordinal);

    private static readonly object ObservationSync = new object();

    internal static void Install(Harmony harmony)
    {
        if (installed)
        {
            return;
        }

        List<MethodBase> targets = FindTargets();

        if (targets.Count == 0)
        {
            Log.Error(
                "[JXUniversalStorage][Paging] No ItemStack[] method was found on " +
                "XUiC_LootContainer or any loaded subclass. " +
                "Player storage remains accessible, but virtual paging is disabled.");
            LogLoadedLootContainerTypes();
            return;
        }

        MethodInfo prefix =
            typeof(JXStorageLootSetSlotsRuntimePatch).GetMethod(
                "Prefix",
                BindingFlags.Static | BindingFlags.NonPublic);

        MethodInfo postfix =
            typeof(JXStorageLootSetSlotsRuntimePatch).GetMethod(
                "Postfix",
                BindingFlags.Static | BindingFlags.NonPublic);

        for (int i = 0; i < targets.Count; i++)
        {
            MethodBase target = targets[i];

            try
            {
                PatchProcessor processor =
                    new PatchProcessor(harmony, target);

                processor.AddPrefix(new HarmonyMethod(prefix));
                processor.AddPostfix(new HarmonyMethod(postfix));
                processor.Patch();

                PatchedMethods.Add(target);

                Log.Out(
                    "[JXUniversalStorage][Paging] Loot subclass slot patch installed on: " +
                    DescribeMethod(target));
            }
            catch (Exception ex)
            {
                Log.Error(
                    "[JXUniversalStorage][Paging] Failed patching " +
                    DescribeMethod(target) + ": " + ex);
            }
        }

        installed = PatchedMethods.Count > 0;

        Log.Out(
            "[JXUniversalStorage][Paging] Loot subclass scan complete. " +
            "Targets found=" + targets.Count +
            ", successfully patched=" + PatchedMethods.Count + ".");

        if (!installed)
        {
            Log.Error(
                "[JXUniversalStorage][Paging] Every discovered loot slot method failed to patch.");
        }
    }

    private static List<MethodBase> FindTargets()
    {
        List<MethodBase> result = new List<MethodBase>();
        Type baseType = typeof(XUiC_LootContainer);
        Type[] types = GetAssemblyTypes(baseType.Assembly);

        for (int t = 0; t < types.Length; t++)
        {
            Type type = types[t];

            if (type == null ||
                !baseType.IsAssignableFrom(type))
            {
                continue;
            }

            MethodInfo[] methods;
            try
            {
                methods =
                    type.GetMethods(
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic |
                        BindingFlags.DeclaredOnly);
            }
            catch
            {
                methods = new MethodInfo[0];
            }

            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];

                if (method == null ||
                    method.IsStatic ||
                    method.IsAbstract ||
                    method.ContainsGenericParameters)
                {
                    continue;
                }

                ParameterInfo[] parameters = method.GetParameters();
                bool hasItemStackArray = false;

                for (int p = 0; p < parameters.Length; p++)
                {
                    Type parameterType = parameters[p].ParameterType;

                    if (parameterType.IsByRef)
                    {
                        parameterType = parameterType.GetElementType();
                    }

                    if (parameterType == typeof(ItemStack[]))
                    {
                        hasItemStackArray = true;
                        break;
                    }
                }

                if (!hasItemStackArray)
                {
                    continue;
                }

                if (!result.Contains(method))
                {
                    result.Add(method);
                }
            }
        }

        result.Sort(delegate(MethodBase a, MethodBase b)
        {
            int scoreA = ScoreMethod(a);
            int scoreB = ScoreMethod(b);
            return scoreB.CompareTo(scoreA);
        });

        return result;
    }

    private static Type[] GetAssemblyTypes(Assembly assembly)
    {
        if (assembly == null)
        {
            return new Type[0];
        }

        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types ?? new Type[0];
        }
        catch
        {
            return new Type[0];
        }
    }

    private static int ScoreMethod(MethodBase method)
    {
        int score = 0;
        string name = method.Name ?? string.Empty;

        if (name.Equals("SetSlots", StringComparison.OrdinalIgnoreCase))
        {
            score += 2000;
        }

        if (name.IndexOf("SetSlots", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            score += 1000;
        }

        if (name.IndexOf("SetItems", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            score += 800;
        }

        if (name.IndexOf("Slot", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            score += 500;
        }

        if (name.IndexOf("Item", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            score += 300;
        }

        if (method.DeclaringType == typeof(XUiC_LootContainer))
        {
            score += 100;
        }
        else
        {
            // Prefer subclass overrides because v0.4.4 proved the base method
            // was patched but never called by the visible player-storage grid.
            score += 500;
        }

        score -= method.GetParameters().Length;
        return score;
    }

    private static void Prefix(
        object __instance,
        MethodBase __originalMethod,
        object[] __args,
        out PagingCallState __state)
    {
        __state = new PagingCallState();

        try
        {
            if (JXStorageLootState.Refreshing ||
                __instance == null ||
                __args == null)
            {
                return;
            }

            XUiC_LootContainer lootController =
                __instance as XUiC_LootContainer;

            if (lootController == null)
            {
                return;
            }

            ITileEntityLootable backend =
                FindBackendInArguments(__args);

            if (backend == null)
            {
                backend =
                    FindBackendOnInstance(__instance);
            }

            int slotsArgumentIndex = -1;
            ItemStack[] argumentSlots = null;

            for (int i = 0; i < __args.Length; i++)
            {
                ItemStack[] candidate =
                    __args[i] as ItemStack[];

                if (candidate != null)
                {
                    slotsArgumentIndex = i;
                    argumentSlots = candidate;
                    break;
                }
            }

            LogCallOnce(
                __originalMethod,
                __instance,
                backend,
                argumentSlots,
                __args);

            if (backend == null || slotsArgumentIndex < 0)
            {
                return;
            }

            if (!JXStorageLootState.IsTargetPlayerStorage(
                    lootController,
                    backend,
                    argumentSlots))
            {
                JXStorageLootState.DeactivateForOtherLoot(
                    backend);

                return;
            }

            ItemStack[] original =
                JXStorageLootState.ReadBackendSlots(
                    backend);

            if (original == null)
            {
                original =
                    argumentSlots;
            }

            if (original == null)
            {
                return;
            }

            ItemStack[] fullSlots =
                JXStorageLootState.EnsureFullArray(
                    original);

            if (original.Length !=
                JXStorageLootState.TotalSlots)
            {
                JXStorageLootState.WriteBackendSlots(
                    backend,
                    fullSlots);
            }

            JXStorageLootState.ActivateFromSlots(
                backend,
                lootController,
                fullSlots);

            __args[slotsArgumentIndex] =
                JXStorageLootState.CreateVisibleSlice();

            __state.Active = true;
            __state.Backend = backend;
            __state.LootController = lootController;
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][Paging] Loot subclass prefix failed on " +
                DescribeMethod(__originalMethod) + ": " + ex);
        }
    }

    private static void Postfix(
        MethodBase __originalMethod,
        PagingCallState __state)
    {
        if (__state == null ||
            !__state.Active ||
            __state.Backend == null ||
            __state.LootController == null)
        {
            return;
        }

        try
        {
            if (!JXStorageLootState.IsActiveBackend(__state.Backend))
            {
                return;
            }

            JXStorageLootState.ActiveGrid =
                __state.LootController;

            JXStorageLootState.RenderVisiblePageDirect();

            Log.Out(
                "[JXUniversalStorage][Paging] Active loot method completed: " +
                DescribeMethod(__originalMethod) +
                ", instance=" +
                __state.LootController.GetType().FullName +
                ", page=" +
                (JXStorageLootState.CurrentPage + 1) +
                "/" + JXStorageLootState.PageCount + ".");
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][Paging] Loot subclass postfix failed on " +
                DescribeMethod(__originalMethod) + ": " + ex);
        }
    }

    private static ITileEntityLootable FindBackendInArguments(
        object[] args)
    {
        if (args == null)
        {
            return null;
        }

        for (int i = 0; i < args.Length; i++)
        {
            ITileEntityLootable backend =
                args[i] as ITileEntityLootable;

            if (backend != null)
            {
                return backend;
            }
        }

        return null;
    }

    private static ITileEntityLootable FindBackendOnInstance(
        object instance)
    {
        if (instance == null)
        {
            return null;
        }

        try
        {
            Type type = instance.GetType();

            while (type != null && type != typeof(object))
            {
                BindingFlags flags =
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly;

                PropertyInfo[] properties =
                    type.GetProperties(flags);

                for (int i = 0; i < properties.Length; i++)
                {
                    PropertyInfo property = properties[i];

                    if (property.GetIndexParameters().Length != 0 ||
                        !typeof(ITileEntityLootable).IsAssignableFrom(
                            property.PropertyType))
                    {
                        continue;
                    }

                    try
                    {
                        ITileEntityLootable backend =
                            property.GetValue(instance, null)
                            as ITileEntityLootable;

                        if (backend != null)
                        {
                            return backend;
                        }
                    }
                    catch
                    {
                    }
                }

                FieldInfo[] fields =
                    type.GetFields(flags);

                for (int i = 0; i < fields.Length; i++)
                {
                    FieldInfo field = fields[i];

                    if (!typeof(ITileEntityLootable).IsAssignableFrom(
                            field.FieldType))
                    {
                        continue;
                    }

                    try
                    {
                        ITileEntityLootable backend =
                            field.GetValue(instance)
                            as ITileEntityLootable;

                        if (backend != null)
                        {
                            return backend;
                        }
                    }
                    catch
                    {
                    }
                }

                type = type.BaseType;
            }
        }
        catch
        {
        }

        return null;
    }

    private static void LogCallOnce(
        MethodBase method,
        object instance,
        ITileEntityLootable backend,
        ItemStack[] slots,
        object[] args)
    {
        string instanceType =
            instance == null
                ? "<null>"
                : instance.GetType().FullName;

        string key =
            DescribeMethod(method) +
            "|" +
            instanceType;

        lock (ObservationSync)
        {
            if (ObservedCalls.Contains(key))
            {
                return;
            }

            ObservedCalls.Add(key);
        }

        string backendType =
            backend == null
                ? "<null>"
                : backend.GetType().FullName;

        int argumentSlotLength =
            slots == null
                ? -1
                : slots.Length;

        ItemStack[] reflected =
            backend == null
                ? null
                : JXStorageLootState.ReadBackendSlots(backend);

        int backendSlotLength =
            reflected == null
                ? -1
                : reflected.Length;

        Log.Warning(
            "[JXUniversalStorage][Paging][Call] method=" +
            DescribeMethod(method) +
            ", instance=" + instanceType +
            ", backend=" + backendType +
            ", argumentSlots=" + argumentSlotLength +
            ", backendSlots=" + backendSlotLength +
            ", args=" + DescribeArguments(args) + ".");
    }

    private static string DescribeArguments(object[] args)
    {
        if (args == null)
        {
            return "<null>";
        }

        string[] labels =
            new string[args.Length];

        for (int i = 0; i < args.Length; i++)
        {
            object value = args[i];

            if (value == null)
            {
                labels[i] = i + ":null";
            }
            else
            {
                ItemStack[] stacks =
                    value as ItemStack[];

                if (stacks != null)
                {
                    labels[i] =
                        i + ":" +
                        value.GetType().FullName +
                        "[" +
                        stacks.Length +
                        "]";
                }
                else
                {
                    labels[i] =
                        i + ":" +
                        value.GetType().FullName;
                }
            }
        }

        return string.Join(", ", labels);
    }

    private static string DescribeMethod(MethodBase method)
    {
        if (method == null)
        {
            return "<null>";
        }

        ParameterInfo[] parameters =
            method.GetParameters();

        string[] labels =
            new string[parameters.Length];

        for (int i = 0; i < parameters.Length; i++)
        {
            labels[i] =
                parameters[i].ParameterType.FullName +
                " " +
                parameters[i].Name;
        }

        string declaringType =
            method.DeclaringType == null
                ? "<unknown>"
                : method.DeclaringType.FullName;

        return
            declaringType +
            "." +
            method.Name +
            "(" +
            string.Join(", ", labels) +
            ")";
    }

    private static void LogLoadedLootContainerTypes()
    {
        Type baseType = typeof(XUiC_LootContainer);
        Type[] types = GetAssemblyTypes(baseType.Assembly);

        for (int i = 0; i < types.Length; i++)
        {
            Type type = types[i];

            if (type != null &&
                baseType.IsAssignableFrom(type))
            {
                Log.Warning(
                    "[JXUniversalStorage][Paging][Type] " +
                    type.FullName);
            }
        }
    }
}



internal static class JXStorageRuntimeLocalizationPatch
{
    private static bool installed;
    private static bool loggedLanguage;
    private static bool loggedOfficialAlias;
    private static bool loadedGeneratedText;
    private static int generatedTextCount;

    // Order: English, Japanese, Korean, Simplified Chinese, Traditional Chinese.
    private static readonly Dictionary<string, string[]> Text =
        new Dictionary<string, string[]>(
            StringComparer.OrdinalIgnoreCase)
        {
            {
                "JXSteelStoragePlayer",
                new string[]
                {
                    "Steel Storage Box",
                    "鋼鉄製収納箱",
                    "강철 보관 상자",
                    "钢储存箱",
                    "鋼儲存箱"
                }
            },
            {
                "JXStainlessFridgePlayer",
                new string[]
                {
                    "Stainless Refrigerator",
                    "ステンレス冷蔵庫",
                    "스테인리스 냉장고",
                    "不锈钢冰箱",
                    "不鏽鋼冰箱"
                }
            },
            {
                "JXLargeGlassFreezerPlayer",
                new string[]
                {
                    "Large Glass Freezer",
                    "大型ガラス冷凍庫",
                    "대형 유리 냉동고",
                    "大型玻璃冷冻柜",
                    "大型玻璃冷凍櫃"
                }
            },
            {
                "JXCommercialFreezerPlayer",
                new string[]
                {
                    "Large Glass Freezer",
                    "大型ガラス冷凍庫",
                    "대형 유리 냉동고",
                    "大型玻璃冷冻柜",
                    "大型玻璃冷凍櫃"
                }
            },
            {
                "JXSmallDrinkCoolerPlayer",
                new string[]
                {
                    "Small Drink Cooler",
                    "小型ドリンククーラー",
                    "소형 음료 냉장고",
                    "小饮料冰柜",
                    "小飲料冰櫃"
                }
            },
            {
                "JXRetroFridgePlayer",
                new string[]
                {
                    "Retro Refrigerator",
                    "レトロ冷蔵庫",
                    "레트로 냉장고",
                    "复古冰箱",
                    "復古冰箱"
                }
            },
            {
                "JXIceMachinePlayer",
                new string[]
                {
                    "Ice Machine",
                    "製氷機",
                    "제빙기",
                    "制冰机",
                    "製冰機"
                }
            },
            {
                "JXMetalCabinetPlayer",
                new string[]
                {
                    "Metal Storage Cabinet",
                    "金属収納キャビネット",
                    "금속 보관 캐비닛",
                    "金属储物柜",
                    "金屬儲物櫃"
                }
            },
            {
                "JXGreenLowCabinetPlayer",
                new string[]
                {
                    "Green Footlocker",
                    "緑色フットロッカー",
                    "녹색 풋로커",
                    "绿色军用储物箱",
                    "綠色軍用儲物箱"
                }
            },

            {
                "JXGlobalStorage_Cabinets",
                new string[]
                {
                    "Cabinets and Lockers",
                    "キャビネット・ロッカー",
                    "캐비닛 및 사물함",
                    "橱柜与储物柜",
                    "櫥櫃與置物櫃"
                }
            },
            {
                "JXGlobalStorage_ShelvesDisplays",
                new string[]
                {
                    "Shelves and Displays",
                    "棚・陳列台",
                    "선반 및 진열대",
                    "货架与展示架",
                    "貨架與展示架"
                }
            },
            {
                "JXGlobalStorage_CratesBoxes",
                new string[]
                {
                    "Crates, Boxes and Chests",
                    "木箱・箱・チェスト",
                    "상자 및 궤짝",
                    "箱子与储物箱",
                    "箱子與儲物箱"
                }
            },
            {
                "JXGlobalStorage_Safes",
                new string[]
                {
                    "Safes",
                    "金庫",
                    "금고",
                    "保险柜",
                    "保險櫃"
                }
            },
            {
                "JXGlobalStorage_ToolsIndustrial",
                new string[]
                {
                    "Toolboxes and Industrial Containers",
                    "工具箱・工業用容器",
                    "공구함 및 산업용 용기",
                    "工具箱与工业容器",
                    "工具箱與工業容器"
                }
            },
            {
                "JXGlobalStorage_ColdStorage",
                new string[]
                {
                    "Refrigerated Storage",
                    "冷蔵・冷凍収納",
                    "냉장 및 냉동 보관",
                    "冷藏与冷冻储物",
                    "冷藏與冷凍儲物"
                }
            },
            {
                "JXGlobalStorage_TrashLaundry",
                new string[]
                {
                    "Bins, Baskets and Laundry",
                    "ゴミ箱・かご・ランドリー",
                    "쓰레기통, 바구니 및 세탁물",
                    "垃圾桶、篮筐与洗衣容器",
                    "垃圾桶、籃筐與洗衣容器"
                }
            },
            {
                "JXGlobalStorage_BagsPiles",
                new string[]
                {
                    "Bags, Piles, Nests and Tents",
                    "バッグ・物資山・巣・テント",
                    "가방, 물자 더미, 둥지 및 텐트",
                    "袋子、物资堆、鸟巢与帐篷",
                    "袋子、物資堆、鳥巢與帳篷"
                }
            },
            {
                "JXGlobalStorage_FurnitureOther",
                new string[]
                {
                    "Other Searchable Furniture",
                    "その他の探索可能家具",
                    "기타 수색 가능한 가구",
                    "其他可搜索家具",
                    "其他可搜索家具"
                }
            },
            {
                "JXGlobalStorageDesc",
                new string[]
                {
                    "Craftable official storage furniture. Hold the variant menu key to choose an appearance. Five pages, 450 slots.",
                    "製作可能な公式収納家具。バリエーションメニューで外観を選択。全5ページ、450スロット。",
                    "제작 가능한 공식 보관 가구입니다. 변형 메뉴에서 외형을 선택하세요. 5페이지, 450칸.",
                    "可制造的官方储物家具；通过变体菜单选择外观。共5页、450格。",
                    "可製造的官方儲物家具；透過變體選單選擇外觀。共5頁、450格。"
                }
            },

            {
                "JXSteelStoragePlayerDesc",
                new string[]
                {
                    "Craftable 450-slot player storage with five pages",
                    "製作可能な450スロット収納 全5ページ",
                    "제작 가능한 450칸 보관함 총 5페이지",
                    "可制造的450格玩家储存设备 共5页",
                    "可製造的450格玩家儲存設備 共5頁"
                }
            },
            {
                "JXStainlessFridgePlayerDesc",
                new string[]
                {
                    "Craftable 450-slot player storage with five pages",
                    "製作可能な450スロット収納 全5ページ",
                    "제작 가능한 450칸 보관함 총 5페이지",
                    "可制造的450格玩家储存设备 共5页",
                    "可製造的450格玩家儲存設備 共5頁"
                }
            },
            {
                "JXLargeGlassFreezerPlayerDesc",
                new string[]
                {
                    "Craftable 450-slot player storage with five pages",
                    "製作可能な450スロット収納 全5ページ",
                    "제작 가능한 450칸 보관함 총 5페이지",
                    "可制造的450格玩家储存设备 共5页",
                    "可製造的450格玩家儲存設備 共5頁"
                }
            },
            {
                "JXCommercialFreezerPlayerDesc",
                new string[]
                {
                    "Craftable 450-slot player storage with five pages",
                    "製作可能な450スロット収納 全5ページ",
                    "제작 가능한 450칸 보관함 총 5페이지",
                    "可制造的450格玩家储存设备 共5页",
                    "可製造的450格玩家儲存設備 共5頁"
                }
            },
            {
                "JXSmallDrinkCoolerPlayerDesc",
                new string[]
                {
                    "Craftable 450-slot player storage with five pages",
                    "製作可能な450スロット収納 全5ページ",
                    "제작 가능한 450칸 보관함 총 5페이지",
                    "可制造的450格玩家储存设备 共5页",
                    "可製造的450格玩家儲存設備 共5頁"
                }
            },
            {
                "JXRetroFridgePlayerDesc",
                new string[]
                {
                    "Craftable 450-slot player storage with five pages",
                    "製作可能な450スロット収納 全5ページ",
                    "제작 가능한 450칸 보관함 총 5페이지",
                    "可制造的450格玩家储存设备 共5页",
                    "可製造的450格玩家儲存設備 共5頁"
                }
            },
            {
                "JXIceMachinePlayerDesc",
                new string[]
                {
                    "Craftable 450-slot player storage with five pages",
                    "製作可能な450スロット収納 全5ページ",
                    "제작 가능한 450칸 보관함 총 5페이지",
                    "可制造的450格玩家储存设备 共5页",
                    "可製造的450格玩家儲存設備 共5頁"
                }
            },
            {
                "JXMetalCabinetPlayerDesc",
                new string[]
                {
                    "Craftable 450-slot player storage with five pages",
                    "製作可能な450スロット収納 全5ページ",
                    "제작 가능한 450칸 보관함 총 5페이지",
                    "可制造的450格玩家储存设备 共5页",
                    "可製造的450格玩家儲存設備 共5頁"
                }
            },
            {
                "JXGreenLowCabinetPlayerDesc",
                new string[]
                {
                    "Craftable 450-slot player storage with five pages",
                    "製作可能な450スロット収納 全5ページ",
                    "제작 가능한 450칸 보관함 총 5페이지",
                    "可制造的450格玩家储存设备 共5页",
                    "可製造的450格玩家儲存設備 共5頁"
                }
            },
};

    private static void LoadGeneratedOfficialText()
    {
        if (loadedGeneratedText)
        {
            return;
        }

        loadedGeneratedText =
            true;

        try
        {
            string assemblyPath =
                Assembly.GetExecutingAssembly().Location;

            string modDirectory =
                Path.GetDirectoryName(
                    assemblyPath);

            if (string.IsNullOrEmpty(modDirectory))
            {
                Log.Warning(
                    "[JXUniversalStorage][Localization] Mod directory was not resolved.");

                return;
            }

            string tablePath =
                Path.Combine(
                    modDirectory,
                    "GlobalStorageLocalization.tsv");

            if (!File.Exists(tablePath))
            {
                Log.Warning(
                    "[JXUniversalStorage][Localization] Missing multilingual table: " +
                    tablePath);

                return;
            }

            string[] lines =
                File.ReadAllLines(
                    tablePath);

            int loaded =
                0;

            for (int i = 1;
                 i < lines.Length;
                 i++)
            {
                string line =
                    lines[i];

                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                string[] columns =
                    line.Split(
                        new char[] { '\t' },
                        StringSplitOptions.None);

                if (columns.Length < 6)
                {
                    continue;
                }

                string key =
                    columns[0].Trim();

                if (string.IsNullOrEmpty(key))
                {
                    continue;
                }

                Text[key] =
                    new string[]
                    {
                        columns[1],
                        columns[2],
                        columns[3],
                        columns[4],
                        columns[5]
                    };

                loaded++;
            }

            generatedTextCount =
                loaded;

            Log.Out(
                "[JXUniversalStorage][Localization] Loaded explicit multilingual names=" +
                generatedTextCount +
                " from GlobalStorageLocalization.tsv.");
        }
        catch (Exception ex)
        {
            Log.Warning(
                "[JXUniversalStorage][Localization] Failed to load multilingual table: " +
                ex.Message);
        }
    }

    internal static void Install(
        Harmony harmony)
    {
        if (installed ||
            harmony == null)
        {
            return;
        }

        LoadGeneratedOfficialText();

        Type localizationType =
            typeof(ItemStack).Assembly.GetType(
                "Localization");

        if (localizationType == null)
        {
            Log.Warning(
                "[JXUniversalStorage][Localization] Localization type was not found.");
            return;
        }

        MethodInfo prefix =
            typeof(JXStorageRuntimeLocalizationPatch).GetMethod(
                "Prefix",
                BindingFlags.Static |
                BindingFlags.NonPublic);

        int patched =
            0;

        MethodInfo[] methods =
            localizationType.GetMethods(
                BindingFlags.Static |
                BindingFlags.Public |
                BindingFlags.NonPublic);

        for (int i = 0;
             i < methods.Length;
             i++)
        {
            MethodInfo method =
                methods[i];

            if (method == null ||
                method.IsAbstract ||
                method.IsGenericMethodDefinition ||
                method.ReturnType != typeof(string))
            {
                continue;
            }

            ParameterInfo[] parameters =
                method.GetParameters();

            bool hasStringArgument =
                false;

            for (int p = 0;
                 p < parameters.Length;
                 p++)
            {
                if (parameters[p].ParameterType == typeof(string))
                {
                    hasStringArgument =
                        true;

                    break;
                }
            }

            if (!hasStringArgument)
            {
                continue;
            }

            try
            {
                harmony.Patch(
                    original: method,
                    prefix: new HarmonyMethod(prefix));

                patched++;
            }
            catch
            {
            }
        }

        installed =
            patched > 0;

        Log.Out(
            "[JXUniversalStorage][Localization] Runtime lookup targets=" +
            patched + ".");
    }

    private static bool Prefix(
        object[] __args,
        ref string __result)
    {
        if (__args == null)
        {
            return true;
        }

        string key =
            null;

        int keyArgumentIndex =
            -1;

        for (int i = 0;
             i < __args.Length;
             i++)
        {
            string candidate =
                __args[i] as string;

            if (!string.IsNullOrEmpty(candidate))
            {
                key =
                    candidate;

                keyArgumentIndex =
                    i;

                break;
            }
        }

        if (string.IsNullOrEmpty(key))
        {
            return true;
        }

        string[] values;

        if (!Text.TryGetValue(
                key,
                out values))
        {
            // Fallback only. The installer-generated table should resolve
            // all 511 JXGS_ keys before reaching this branch.
            const string officialAliasPrefix =
                "JXGS_";

            if (keyArgumentIndex >= 0 &&
                key.StartsWith(
                    officialAliasPrefix,
                    StringComparison.OrdinalIgnoreCase))
            {
                string officialKey =
                    key.Substring(
                        officialAliasPrefix.Length);

                if (!string.IsNullOrEmpty(officialKey))
                {
                    __args[keyArgumentIndex] =
                        officialKey;

                    if (!loggedOfficialAlias)
                    {
                        loggedOfficialAlias =
                            true;

                        Log.Out(
                            "[JXUniversalStorage][Localization] Fallback official alias " +
                            key +
                            " -> " +
                            officialKey +
                            ".");
                    }
                }

                return true;
            }

            return true;
        }

        string language =
            ResolveLanguage();

        int index =
            ResolveLanguageIndex(
                language);

        __result =
            values[index];

        if (!loggedLanguage)
        {
            loggedLanguage =
                true;

            Log.Out(
                "[JXUniversalStorage][Localization] Runtime language=" +
                language +
                ", example=" +
                key +
                " -> " +
                __result + ".");
        }

        return false;
    }

    private static int ResolveLanguageIndex(
        string language)
    {
        string normalized =
            (language ?? string.Empty)
            .Trim()
            .ToLowerInvariant()
            .Replace(
                "_",
                "-");

        if (normalized == "japanese" ||
            normalized == "ja" ||
            normalized.StartsWith("ja-"))
        {
            return 1;
        }

        if (normalized == "koreana" ||
            normalized == "korean" ||
            normalized == "ko" ||
            normalized.StartsWith("ko-"))
        {
            return 2;
        }

        if (normalized == "schinese" ||
            normalized == "zh-cn" ||
            normalized == "zh-sg" ||
            normalized == "zh-hans" ||
            normalized.StartsWith("zh-hans-"))
        {
            return 3;
        }

        if (normalized == "tchinese" ||
            normalized == "zh-tw" ||
            normalized == "zh-hk" ||
            normalized == "zh-mo" ||
            normalized == "zh-hant" ||
            normalized.StartsWith("zh-hant-"))
        {
            return 4;
        }

        return 0;
    }

    private static string ResolveLanguage()
    {
        try
        {
            Type localizationType =
                typeof(ItemStack).Assembly.GetType(
                    "Localization");

            if (localizationType != null)
            {
                BindingFlags flags =
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic;

                string[] names =
                    new string[]
                    {
                        "language",
                        "Language",
                        "currentLanguage",
                        "CurrentLanguage",
                        "selectedLanguage",
                        "SelectedLanguage"
                    };

                for (int i = 0;
                     i < names.Length;
                     i++)
                {
                    PropertyInfo property =
                        localizationType.GetProperty(
                            names[i],
                            flags);

                    if (property != null &&
                        property.PropertyType == typeof(string) &&
                        property.GetIndexParameters().Length == 0)
                    {
                        string value =
                            property.GetValue(
                                null,
                                null)
                            as string;

                        if (!string.IsNullOrWhiteSpace(value))
                        {
                            return value;
                        }
                    }

                    FieldInfo field =
                        localizationType.GetField(
                            names[i],
                            flags);

                    if (field != null &&
                        field.FieldType == typeof(string))
                    {
                        string value =
                            field.GetValue(
                                null)
                            as string;

                        if (!string.IsNullOrWhiteSpace(value))
                        {
                            return value;
                        }
                    }
                }

                MethodInfo[] methods =
                    localizationType.GetMethods(
                        flags);

                for (int i = 0;
                     i < methods.Length;
                     i++)
                {
                    MethodInfo method =
                        methods[i];

                    string methodName =
                        method.Name ??
                        string.Empty;

                    if (method.ReturnType != typeof(string) ||
                        method.GetParameters().Length != 0 ||
                        methodName.IndexOf(
                            "language",
                            StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    string value =
                        method.Invoke(
                            null,
                            null)
                        as string;

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value;
                    }
                }
            }
        }
        catch
        {
        }

        try
        {
            string culture =
                System.Globalization.CultureInfo
                    .CurrentUICulture
                    .Name;

            if (!string.IsNullOrWhiteSpace(culture))
            {
                return culture;
            }
        }
        catch
        {
        }

        return "english";
    }
}

internal static class JXStorageLootSlotEventRuntimePatch
{
    private static bool installed;

    internal static void Install(
        Harmony harmony)
    {
        if (installed ||
            harmony == null)
        {
            return;
        }

        MethodInfo prefix =
            typeof(JXStorageLootSlotEventRuntimePatch).GetMethod(
                "Prefix",
                BindingFlags.Static |
                BindingFlags.NonPublic);

        int targets =
            0;

        MethodInfo[] methods =
            typeof(XUiC_LootContainer).GetMethods(
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);

        for (int i = 0;
             i < methods.Length;
             i++)
        {
            MethodInfo method =
                methods[i];

            if (method == null ||
                !method.Name.Equals(
                    "HandleLootSlotChangedEvent",
                    StringComparison.Ordinal))
            {
                continue;
            }

            ParameterInfo[] parameters =
                method.GetParameters();

            if (parameters.Length != 2 ||
                parameters[0].ParameterType != typeof(int) ||
                parameters[1].ParameterType != typeof(ItemStack))
            {
                continue;
            }

            try
            {
                harmony.Patch(
                    original: method,
                    prefix: new HarmonyMethod(prefix));

                targets++;

                Log.Out(
                    "[JXUniversalStorage][SlotMap] Patched " +
                    method.DeclaringType.FullName +
                    "." +
                    method.Name +
                    "(Int32, ItemStack).");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[JXUniversalStorage][SlotMap] Could not patch " +
                    method +
                    ": " +
                    ex.Message);
            }
        }

        installed =
            targets > 0;

        Log.Out(
            "[JXUniversalStorage][SlotMap] Exact loot slot targets=" +
            targets +
            ".");
    }

    private static bool Prefix(
        XUiC_LootContainer __instance,
        object[] __args)
    {
        try
        {
            if (__args == null ||
                __args.Length < 2 ||
                !(__args[0] is int))
            {
                return true;
            }

            int slotNumber =
                (int)__args[0];

            ItemStack stack =
                __args[1] as ItemStack;

            bool owned =
                JXStorageLootState.HandleDirectLootSlotChange(
                    __instance,
                    slotNumber,
                    stack,
                    "XUiC_LootContainer.HandleLootSlotChangedEvent");

            return !owned;
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][SlotMap] Exact loot slot prefix failed; vanilla write suppressed only when active state is known: " +
                ex);

            return !JXStorageLootState.Active;
        }
    }
}


internal static class JXStorageSortRuntimePatch
{
    private static bool installed;

    internal static void Install(Harmony harmony)
    {
        if (installed || harmony == null)
        {
            return;
        }

        MethodInfo target = typeof(XUiC_ContainerStandardControls).GetMethod(
            "Sort",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        if (target == null)
        {
            Log.Error("[JXUniversalStorage][Sort] Official XUiC_ContainerStandardControls.Sort was not found.");
            return;
        }

        MethodInfo prefix = typeof(JXStorageSortRuntimePatch).GetMethod(
            "Prefix",
            BindingFlags.Static | BindingFlags.NonPublic);

        harmony.Patch(original: target, prefix: new HarmonyMethod(prefix));
        installed = true;

        Log.Out("[JXUniversalStorage][Sort] Official container organizer patched globally for all JX paged storage categories. " +
                "Custom 全整 button is disabled.");
    }

    private static bool Prefix(object __instance, object[] __args)
    {
        try
        {
            int pressedPage = JXStorageLootState.CurrentPage;

            if (JXStorageLootState.TryHandleSortPressed(__instance, __args))
            {
                Log.Out("[JXUniversalStorage][Sort] Official container organizer used while viewing page " +
                        (pressedPage + 1) + "/" + JXStorageLootState.PageCount +
                        "; sorted all 450 slots and returned to page 1.");
                return false;
            }
        }
        catch (Exception ex)
        {
            Log.Error("[JXUniversalStorage][Sort] Official organizer prefix failed: " + ex);
        }

        return true;
    }
}


[HarmonyPatch(typeof(XUiC_LootContainer), "OnTileEntityChanged")]
internal static class JXStorageLootOnTileEntityChangedPatch
{
    [HarmonyPrefix]
    private static bool Prefix(
        XUiC_LootContainer __instance,
        ITileEntity _te)
    {
        try
        {
            if (JXStorageLootState.HandleTileEntityChanged(
                    __instance,
                    _te))
            {
                return false;
            }
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][Paging] OnTileEntityChanged prefix failed: " +
                ex);
        }

        return true;
    }
}

[HarmonyPatch(typeof(XUiC_LootContainer), "UpdateBackend")]
internal static class JXStorageLootStrongUpdateBackendPatch
{
    [HarmonyPrefix]
    private static bool Prefix(
        XUiC_LootContainer __instance,
        ref ItemStack[] __0)
    {
        try
        {
            if (JXStorageLootState.Refreshing &&
                __instance != null &&
                __instance == JXStorageLootState.ActiveGrid)
            {
                // Rendering an empty virtual page must never be treated as
                // a request to overwrite the real storage backend.
                return false;
            }

            __0 = JXStorageLootState.MergeVisibleUpdate(
                __instance,
                __0);
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][Paging] Strong UpdateBackend merge failed: " +
                ex);
        }

        return true;
    }
}

[HarmonyPatch(typeof(XUiC_ItemStackGrid), "HandleSlotChangedEvent")]
internal static class JXStorageLootSlotChangedPatch
{
    [HarmonyPrefix]
    private static bool Prefix(
        XUiC_ItemStackGrid __instance,
        ref int __0,
        out JXStorageLootSlotChangeState __state)
    {
        __state =
            new JXStorageLootSlotChangeState();

        try
        {
            if (JXStorageLootState.HandleDirectGridSlotChange(
                    __instance,
                    __0))
            {
                // The direct 450-slot writer already translated page-local
                // 0..89 into global 0..449. Never allow the vanilla base
                // handler to write the local number into backend page 1.
                return false;
            }
        }
        catch (Exception ex)
        {
            Log.Error(
                "[JXUniversalStorage][SlotMap] Base grid slot fallback failed: " +
                ex);

            if (JXStorageLootState.Active &&
                __instance == JXStorageLootState.ActiveGrid)
            {
                return false;
            }
        }

        return true;
    }

    [HarmonyPostfix]
    private static void Postfix(JXStorageLootSlotChangeState __state)
    {
        // No postfix backend import. The direct page-slot writer is the
        // only authority for active 450-slot storage.
    }
}

[HarmonyPatch(typeof(XUiC_TabSelector), "Init")]
internal static class JXStorageLootSelectorInitPatch
{
    private const string PreviousBindingTag = "JXUniversalPreviousBound";
    private const string NextBindingTag = "JXUniversalNextBound";

    [HarmonyPostfix]
    private static void Postfix(XUiC_TabSelector __instance)
    {
        try
        {
            if (!JXStorageLootState.IsPagedSelector(__instance))
            {
                return;
            }

            JXStorageLootState.ActiveSelector = __instance;
            XUiC_SimpleButton previous = __instance.GetChildById("jxUniversalStoragePreviousPageButton") as XUiC_SimpleButton;
            XUiC_SimpleButton next = __instance.GetChildById("jxUniversalStorageNextPageButton") as XUiC_SimpleButton;

            if (previous != null && previous.Tag != PreviousBindingTag)
            {
                previous.Tag = PreviousBindingTag;
                previous.OnPressed += delegate(XUiController sender, int isPressed)
                {
                    if (isPressed != 0)
                    {
                        JXStorageLootState.ChangePage(__instance, -1);
                    }
                };
            }

            if (next != null && next.Tag != NextBindingTag)
            {
                next.Tag = NextBindingTag;
                next.OnPressed += delegate(XUiController sender, int isPressed)
                {
                    if (isPressed != 0)
                    {
                        JXStorageLootState.ChangePage(__instance, 1);
                    }
                };
            }

            JXStorageLootState.ApplySelectorState();
        }
        catch (Exception ex)
        {
            Log.Warning("[JXUniversalStorage][Paging] Pager init failed: " + ex.Message);
        }
    }
}

[HarmonyPatch(typeof(XUiC_TabSelector), "set_SelectedTabIndex")]
internal static class JXStorageLootSelectedPagePatch
{
    [HarmonyPostfix]
    private static void Postfix(XUiC_TabSelector __instance)
    {
        if (!JXStorageLootState.IsPagedSelector(__instance) ||
            JXStorageLootState.ChangingPage)
        {
            return;
        }

        JXStorageLootState.ActiveSelector = __instance;
        JXStorageLootState.SetPage(__instance.SelectedTabIndex);
    }
}

[HarmonyPatch(typeof(XUiC_TabSelector), "Update")]
internal static class JXStorageLootMouseWheelPatch
{
    private const float ScrollThreshold = 0.01f;
    private static readonly long ScrollCooldownTicks =
        TimeSpan.FromMilliseconds(120.0).Ticks;

    private static readonly Type InputType =
        Type.GetType("UnityEngine.Input, UnityEngine.InputLegacyModule", false);
    private static readonly PropertyInfo MouseScrollDeltaProperty =
        InputType == null
            ? null
            : InputType.GetProperty(
                "mouseScrollDelta",
                BindingFlags.Public | BindingFlags.Static);

    private static readonly Type UICameraType = FindLoadedType("UICamera");
    private static readonly PropertyInfo HoveredObjectProperty =
        UICameraType == null
            ? null
            : UICameraType.GetProperty(
                "hoveredObject",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
    private static readonly FieldInfo HoveredObjectField =
        UICameraType == null
            ? null
            : UICameraType.GetField(
                "hoveredObject",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

    private static FieldInfo vectorYField;
    private static PropertyInfo vectorYProperty;
    private static long lastScrollTicks;

    [HarmonyPostfix]
    private static void Postfix(XUiC_TabSelector __instance)
    {
        try
        {
            if (!JXStorageLootState.Active ||
                !JXStorageLootState.IsPagedSelector(__instance) ||
                __instance.viewComponent == null ||
                !__instance.viewComponent.IsVisible ||
                !__instance.viewComponent.IsActiveInHierarchy)
            {
                return;
            }

            float scroll = ReadMouseWheel();
            if (Math.Abs(scroll) < ScrollThreshold ||
                !IsMouseOverLootWindow())
            {
                return;
            }

            long now = DateTime.UtcNow.Ticks;
            if (now - lastScrollTicks < ScrollCooldownTicks)
            {
                return;
            }

            lastScrollTicks = now;
            JXStorageLootState.ChangePage(
                __instance,
                scroll > 0.0f ? -1 : 1);
        }
        catch
        {
            // Mouse-wheel paging must never block normal looting.
        }
    }

    private static Type FindLoadedType(string fullName)
    {
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            try
            {
                Type found = assemblies[i].GetType(fullName, false);
                if (found != null)
                {
                    return found;
                }
            }
            catch
            {
            }
        }

        return null;
    }

    private static object GetHoveredObject()
    {
        if (HoveredObjectProperty != null)
        {
            return HoveredObjectProperty.GetValue(null, null);
        }

        if (HoveredObjectField != null)
        {
            return HoveredObjectField.GetValue(null);
        }

        return null;
    }

    private static object GetMember(object target, string name)
    {
        if (target == null)
        {
            return null;
        }

        BindingFlags flags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        Type type = target.GetType();

        PropertyInfo property = type.GetProperty(name, flags);
        if (property != null && property.GetIndexParameters().Length == 0)
        {
            return property.GetValue(target, null);
        }

        FieldInfo field = type.GetField(name, flags);
        return field == null ? null : field.GetValue(target);
    }

    private static string GetObjectName(object target)
    {
        object name = GetMember(target, "name");
        return name == null ? string.Empty : Convert.ToString(name);
    }

    private static bool IsLootHierarchyName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        return name.IndexOf("windowLooting", StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.Equals("queue", StringComparison.OrdinalIgnoreCase) ||
               name.IndexOf("jxUniversalStoragePager", StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("jxUniversalStoragePreviousPageButton", StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("jxUniversalStorageNextPageButton", StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("jxUniversalStoragePageIndicator", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsMouseOverLootWindow()
    {
        object gameObject = GetHoveredObject();

        for (int depth = 0; gameObject != null && depth < 32; depth++)
        {
            if (IsLootHierarchyName(GetObjectName(gameObject)))
            {
                return true;
            }

            object transform = GetMember(gameObject, "transform");
            object parent = GetMember(transform, "parent");
            gameObject = GetMember(parent, "gameObject");
        }

        return false;
    }

    private static float ReadMouseWheel()
    {
        if (MouseScrollDeltaProperty == null)
        {
            return 0.0f;
        }

        object vector = MouseScrollDeltaProperty.GetValue(null, null);
        if (vector == null)
        {
            return 0.0f;
        }

        Type vectorType = vector.GetType();
        if (vectorYField == null && vectorYProperty == null)
        {
            vectorYField =
                vectorType.GetField(
                    "y",
                    BindingFlags.Public | BindingFlags.Instance);

            if (vectorYField == null)
            {
                vectorYProperty =
                    vectorType.GetProperty(
                        "y",
                        BindingFlags.Public | BindingFlags.Instance);
            }
        }

        object value =
            vectorYField != null
                ? vectorYField.GetValue(vector)
                : (vectorYProperty == null
                    ? null
                    : vectorYProperty.GetValue(vector, null));

        return value == null ? 0.0f : Convert.ToSingle(value);
    }
}


