using MegaCrit.Sts2.Core.Entities.FoolArrows;
using System.Collections;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace UndoAndRestartCode;

internal sealed class ObjectGraphSnapshot
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly MethodInfo MemberwiseCloneMethod =
        typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!;
    // Capture walks hundreds of models per snapshot. Cache the per-type field
    // list (already filtered) so reflection metadata is resolved once per type
    // instead of once per object.
    private static readonly Dictionary<Type, FieldInfo[]> FieldCache = new();
    private readonly object _root;
    private readonly FieldInfo[] _fields;
    private readonly object?[] _values;

    private ObjectGraphSnapshot(object root, List<AbstractModel>? referencedModels)
    {
        _root = root;
        _fields = SnapshotFields(root.GetType());
        _values = new object?[_fields.Length];
        Dictionary<object, object> visited = new(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < _fields.Length; i++)
        {
            _values[i] = Clone(_fields[i].GetValue(root), root, visited, referencedModels);
        }
    }

    /// <summary>
    /// Mutable models that the root's graph points to are kept by reference, so they
    /// need snapshots of their own; they are added to <paramref name="referencedModels"/>
    /// (possibly more than once).
    /// </summary>
    public static ObjectGraphSnapshot Capture(object root, List<AbstractModel>? referencedModels = null)
    {
        return new ObjectGraphSnapshot(root, referencedModels);
    }

    public void Restore(object root)
    {
        if (!ReferenceEquals(root, _root))
        {
            throw new InvalidOperationException(
                $"Snapshot root changed from {_root.GetType().Name} to {root.GetType().Name}.");
        }

        Dictionary<object, object> visited = new(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < _fields.Length; i++)
        {
            FieldInfo field = _fields[i];
            object? captured = _values[i];
            object? current = field.GetValue(root);
            if (ReferenceEquals(current, captured))
            {
                continue;
            }

            if (field.IsInitOnly && TryRestoreContainer(current, captured, root, visited))
            {
                continue;
            }

            try
            {
                object? value = Clone(captured, root, visited);
                field.SetValue(root, value);
                if (value is DynamicVarSet vars && root is AbstractModel model)
                {
                    // DynamicVarSet.Clone computes CalculatedVar bases from the set the
                    // model holds at that moment, which was still the abandoned one.
                    vars.InitializeWithOwner(model);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Snapshot field restore failed: {root.GetType().FullName}.{field.Name}.",
                    ex);
            }
        }
    }

    public static object? CloneValue(object? value, object? owner = null)
    {
        return Clone(value, owner, new Dictionary<object, object>(ReferenceEqualityComparer.Instance));
    }

    private static object? Clone(
        object? value,
        object? owner,
        Dictionary<object, object> visited,
        List<AbstractModel>? referencedModels = null)
    {
        if (value == null)
        {
            return null;
        }

        if (value is AbstractModel { IsMutable: true } referencedModel)
        {
            referencedModels?.Add(referencedModel);
        }

        Type type = value.GetType();
        if (IsAtomic(type) || IsIdentity(value) || ShouldPreserveReference(value))
        {
            return value;
        }

        if (visited.TryGetValue(value, out object? existing))
        {
            return existing;
        }

        if (value is Rng rng)
        {
            Rng clone = new(rng.ToSerializable());
            visited[rng] = clone;
            return clone;
        }

        if (value is CardEnergyCost energyCost && owner is CardModel card)
        {
            return energyCost.Clone(card);
        }

        if (value is DynamicVarSet vars && owner is AbstractModel model)
        {
            return vars.Clone(model);
        }

        if (type.IsArray)
        {
            Array source = (Array)value;
            Array copy = Array.CreateInstance(type.GetElementType()!, source.Length);
            visited[value] = copy;
            for (int i = 0; i < source.Length; i++)
            {
                copy.SetValue(Clone(source.GetValue(i), owner, visited, referencedModels), i);
            }

            return copy;
        }

        if (value is IDictionary dictionary)
        {
            IDictionary copy = CreateDictionary(type);
            visited[value] = copy;
            foreach (DictionaryEntry entry in dictionary)
            {
                copy.Add(
                    Clone(entry.Key, owner, visited, referencedModels)!,
                    Clone(entry.Value, owner, visited, referencedModels));
            }

            return copy;
        }

        if (TryCloneSet(value, type, owner, visited, referencedModels, out object? setCopy))
        {
            return setCopy;
        }

        if (value is IList list)
        {
            IList copy = CreateList(type);
            visited[value] = copy;
            foreach (object? item in list)
            {
                copy.Add(Clone(item, owner, visited, referencedModels));
            }

            return copy;
        }

        return CloneObjectByFields(value, owner, visited, referencedModels);
    }

    private static object CloneObjectByFields(
        object value,
        object? owner,
        Dictionary<object, object> visited,
        List<AbstractModel>? referencedModels)
    {
        Type type = value.GetType();
        object clone = MemberwiseCloneMethod.Invoke(value, null)!;
        visited[value] = clone;
        foreach (FieldInfo field in SnapshotFields(type))
        {
            object? child = field.GetValue(value);
            object? childClone = Clone(child, owner, visited, referencedModels);
            if (ReferenceEquals(child, childClone))
            {
                continue;
            }

            try
            {
                field.SetValue(clone, childClone);
            }
            catch (Exception ex)
            {
                object? cloneChild = field.GetValue(clone);
                if (!TryRestoreContainer(cloneChild, childClone, owner, visited))
                {
                    throw new InvalidOperationException(
                        $"Snapshot clone failed: {type.FullName}.{field.Name}.",
                        ex);
                }
            }
        }

        return clone;
    }

    private static bool TryRestoreContainer(
        object? destination,
        object? source,
        object? owner,
        Dictionary<object, object> visited)
    {
        if (destination == null || source == null)
        {
            return false;
        }

        if (destination is IDictionary destinationDictionary &&
            source is IDictionary sourceDictionary)
        {
            destinationDictionary.Clear();
            foreach (DictionaryEntry entry in sourceDictionary)
            {
                destinationDictionary.Add(
                    Clone(entry.Key, owner, visited)!,
                    Clone(entry.Value, owner, visited));
            }

            return true;
        }

        if (destination is IList destinationList && source is IList sourceList)
        {
            destinationList.Clear();
            foreach (object? item in sourceList)
            {
                destinationList.Add(Clone(item, owner, visited));
            }

            return true;
        }

        Type destinationType = destination.GetType();
        if (destinationType.IsGenericType &&
            destinationType.GetGenericTypeDefinition() == typeof(HashSet<>) &&
            source.GetType() == destinationType)
        {
            destinationType.GetMethod("Clear")!.Invoke(destination, null);
            MethodInfo add = destinationType.GetMethod("Add")!;
            foreach (object? item in (IEnumerable)source)
            {
                add.Invoke(destination, new[] { Clone(item, owner, visited) });
            }

            return true;
        }

        if (!IsAtomic(destinationType) &&
            !IsIdentity(destination) &&
            !ShouldPreserveReference(destination) &&
            destinationType == source.GetType())
        {
            foreach (FieldInfo field in SnapshotFields(destinationType))
            {
                object? sourceValue = field.GetValue(source);
                object? destinationValue = field.GetValue(destination);
                if (ReferenceEquals(destinationValue, sourceValue))
                {
                    continue;
                }

                if (field.IsInitOnly &&
                    TryRestoreContainer(destinationValue, sourceValue, owner, visited))
                {
                    continue;
                }

                try
                {
                    field.SetValue(destination, Clone(sourceValue, owner, visited));
                }
                catch (Exception ex)
                {
                    if (!TryRestoreContainer(destinationValue, sourceValue, owner, visited))
                    {
                        throw new InvalidOperationException(
                            $"Snapshot container restore failed: {destinationType.FullName}.{field.Name}.",
                            ex);
                    }
                }
            }

            return true;
        }

        return false;
    }

    private static bool IsAtomic(Type type)
    {
        return type.IsPrimitive ||
               type.IsEnum ||
               type == typeof(string) ||
               type == typeof(Type) ||
               type == typeof(decimal) ||
               type == typeof(DateTime) ||
               type == typeof(DateTimeOffset) ||
               type == typeof(TimeSpan) ||
               type == typeof(Guid) ||
               type == typeof(Vector2) ||
               type == typeof(Vector2I) ||
               type == typeof(Vector3) ||
               type == typeof(Vector3I) ||
               type == typeof(Vector4) ||
               type == typeof(Color) ||
               type == typeof(StringName) ||
               type == typeof(ModelId);
    }

    private static bool IsIdentity(object value)
    {
        return value is AbstractModel ||
               value is Player ||
               value is Creature ||
               value is CombatState ||
               value is RunState ||
               // MonsterModel keeps the run's RNG set by reference; a clone would give each
               // restored monster its own MonsterAi stream. RunStateSnapshot restores the
               // set's values in place.
               value is RunRngSet ||
               value is PlayerRngSet ||
               value is CardPile ||
               // 0.113 Fool arrows: the same slot objects are shared by the player
               // and ImpaledPower; cloning them split that identity on every restore.
               // Their mutable fields are restored by CombatSnapshot.PlayerState.
               value is ArrowSlot;
    }

    private static bool ShouldPreserveReference(object value)
    {
        return value is GodotObject ||
               value is Delegate ||
               value is Task ||
               value is CancellationTokenSource ||
               value is WaitHandle ||
               value is Type ||
               value.GetType().Namespace?.StartsWith("System.Reflection", StringComparison.Ordinal) == true;
    }

    private static bool ShouldSkipField(FieldInfo field)
    {
        return field.IsStatic ||
               typeof(Delegate).IsAssignableFrom(field.FieldType) ||
               typeof(Task).IsAssignableFrom(field.FieldType) ||
               typeof(GodotObject).IsAssignableFrom(field.FieldType) ||
               typeof(CancellationTokenSource).IsAssignableFrom(field.FieldType);
    }

    /// <summary>
    /// Instance fields of the type and its bases that participate in snapshots.
    /// </summary>
    private static FieldInfo[] SnapshotFields(Type type)
    {
        if (FieldCache.TryGetValue(type, out FieldInfo[]? cached))
        {
            return cached;
        }

        List<FieldInfo> fields = new();
        for (Type? current = type; current != null && current != typeof(object); current = current.BaseType)
        {
            fields.AddRange(current
                .GetFields(Fields | BindingFlags.DeclaredOnly)
                .Where(field => !ShouldSkipField(field)));
        }

        FieldInfo[] result = fields.ToArray();
        FieldCache[type] = result;
        return result;
    }

    private static IDictionary CreateDictionary(Type type)
    {
        if (!type.IsInterface && !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) != null)
        {
            return (IDictionary)Activator.CreateInstance(type)!;
        }

        Type[] arguments = type.IsGenericType
            ? type.GetGenericArguments()
            : new[] { typeof(object), typeof(object) };
        return (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(arguments))!;
    }

    private static IList CreateList(Type type)
    {
        if (!type.IsArray &&
            !type.IsInterface &&
            !type.IsAbstract &&
            type.GetConstructor(Type.EmptyTypes) != null)
        {
            return (IList)Activator.CreateInstance(type)!;
        }

        Type itemType = type.IsGenericType ? type.GetGenericArguments()[0] : typeof(object);
        return (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType))!;
    }

    private static bool TryCloneSet(
        object source,
        Type type,
        object? owner,
        Dictionary<object, object> visited,
        List<AbstractModel>? referencedModels,
        out object? copy)
    {
        copy = null;
        if (!type.IsGenericType || type.GetGenericTypeDefinition() != typeof(HashSet<>))
        {
            return false;
        }

        if (IsAtomic(type.GetGenericArguments()[0]))
        {
            // The items need no cloning, so use HashSet's copy constructor.
            copy = Activator.CreateInstance(type, source)!;
            visited[source] = copy;
            return true;
        }

        copy = Activator.CreateInstance(type)!;
        visited[source] = copy;
        MethodInfo add = type.GetMethod("Add")!;
        foreach (object? item in (IEnumerable)source)
        {
            add.Invoke(copy, new[] { Clone(item, owner, visited, referencedModels) });
        }

        return true;
    }
}
