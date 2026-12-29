// The MIT License(MIT)
//
// Copyright(c) 2021 Alberto Rodriguez Orozco & LiveCharts Contributors
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System.Collections;
using System.Globalization;
using System.Text.Json;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsGeneratedCode;

namespace LiveChartsCore.Json;

// the changes after the chart is created
internal sealed partial class JsonReader
{
    private readonly Dictionary<string, object> _ids = [];

    // the ids of what is being read, they are in the chart when all of it is read without errors
    private readonly Dictionary<string, object> _newIds = [];

    private bool _hasChanges;

    // the object, or the list, that is being replaced, its ids can be used again
    private object? _replaced;

    /// <summary>The object with an id, null when there is none.</summary>
    public object? Find(string id) => _ids.TryGetValue(id, out var target) ? target : null;

    /// <summary>True when the chart changed after the last call.</summary>
    public bool TakeChanges()
    {
        var result = _hasChanges;
        _hasChanges = false;
        return result;
    }

    /// <summary>
    /// Runs an operation, or a list of them in order. An operation with an error does nothing, the ones before it are done.
    /// </summary>
    /// <param name="v">The operations.</param>
    /// <param name="defaultTarget">The object of the operations that do not have a "target".</param>
    /// <returns>The JSON of the last "get".</returns>
    public string? Apply(JsonElement v, object defaultTarget)
    {
        return Apart(() =>
        {
            string? result = null;

            if (v.ValueKind != JsonValueKind.Array)
            {
                ApplyOne(v, null, defaultTarget, ref result);
                return result;
            }

            var i = 0;
            foreach (var item in v.EnumerateArray()) ApplyOne(item, i++, defaultTarget, ref result);

            return result;
        });
    }

    /// <summary>The "set" of a property of an object, without the rest of an operation: a function does it for many points.</summary>
    public void Apply(object target, string name, JsonElement v) =>
        _ = Apart(() =>
        {
            _path.Add((name, 0));

            try
            {
                Set(target, (name, 0), ReplaceResources(v));
                SetIds();
                _hasChanges = true;
                if (target is PieChart pie && name == "series") SetGaugeRings(pie);
                return true;
            }
            catch (Exception e) when (e is not JsonChartException)
            {
                throw Error(e.Message);
            }
            finally
            {
                _newIds.Clear();
                _replaced = null;
            }
        });

    private void ApplyOne(JsonElement v, int? position, object defaultTarget, ref string? result)
    {
        // an error in the operation says its position, and an error in the chart says the place in the chart
        _path.Clear();
        if (position is not null) _path.Add((null, position.Value));

        try
        {
            if (v.ValueKind != JsonValueKind.Object) throw NotA("an operation, { \"op\", \"target\", \"path\", ... }", v);

            var op = Read(v, "op", ReadString);

            CheckNames(v, op switch
            {
                "get" or "clear" => ["op", "target", "path"],
                "set" or "add" => ["op", "target", "path", "value"],
                "insert" => ["op", "target", "path", "index", "value"],
                "removeAt" => ["op", "target", "path", "index"],
                _ => throw Error($"\"{op}\" is not an operation: get, set, add, insert, removeAt, clear")
            });

            var id = Read(v, "target", ReadString, null!);
            var target = id is null ? defaultTarget : Find(id) ?? throw Error($"there is no object with the id \"{id}\"");
            var path = Read(v, "path", ReadPath);
            var index = op is "insert" or "removeAt" ? Read(v, "index", ReadInt) : 0;
            var value = op is "set" or "add" or "insert" ? Read(v, "value", ReplaceResources) : default;

            _path.Clear();
            if (id is not null) _path.Add((id, 0));

            // the last part is what changes
            for (var i = 0; i < path.Count - 1; i++)
            {
                _path.Add(path[i]);
                target = Get(target, path[i]) ?? throw Error("it is null");
            }

            var last = path[^1];
            _path.Add(last);

            switch (op)
            {
                case "get": result = ToJson(ToDates(target, last.Name, Get(target, last))); return;
                case "set": Set(target, last, value); break;
                default: ChangeList(op, target, last, index, value); break;
            }

            SetIds();
            _hasChanges = true;

            // the value of each gauge is in the position of its ring
            if (id is null && defaultTarget is PieChart pie && path[0].Name == "series" && path.Count <= 2) SetGaugeRings(pie);
        }
        catch (Exception e) when (e is not JsonChartException)
        {
            // LiveCharts does not accept the value
            throw Error(e.Message);
        }
        finally
        {
            _newIds.Clear();
            _replaced = null;
        }
    }

    private void Set(object target, (string? Name, int Index) part, JsonElement v)
    {
        if (part.Name is not { } name)
        {
            _replaced = Get(target, part);
            var list = GetJsonList(target);
            ((IList)list)[part.Index] = list.ReadItem(v);
            return;
        }

        if (target is SpecModel model)
        {
            // a new name is a mistake more often than a new value
            _ = Get(target, part);
            model[name] = SpecModel.Read(v);
            return;
        }

        if (name is "id" or "type" or "chart" or "modelType" or "mapping" or "key" or "resources" or "defaults" && target is not IList)
            throw Error($"\"{name}\" can not change, set a new object");

        if (target is Axis && name is "interval" or "dateFormatter" or "timeFormatter" or "logBase")
            throw Error($"\"{name}\" can not change, set a new axis");

        if (name == "pointerDown") throw Error("\"pointerDown\" can not change, set a new object");

        if ((target is ISeries && name == "dataLabel") || (target is JsonVisual && name == "element") || (target is GeoVisualElement && name == "visual") ||
            (target is JsonTooltip or JsonLegend && (name is "content" or "itemTemplate" || Array.IndexOf(s_box, name) >= 0)))
            throw Error($"\"{name}\" can not change, set a new object");

        // the data has no ids
        if (name != "values" && CanHaveIds(target, name)) _replaced = Get(target, part);

        if (!TrySetProperty(target, name, v)) throw Error("there is no property with this name");
    }

    /// <summary>The methods of a C# collection.</summary>
    private void ChangeList(string op, object target, (string? Name, int Index) part, int index, JsonElement v)
    {
        var value = Get(target, part);
        var list = value as IList;
        if (value is not null && list is null) throw Error("it is not a list");

        var count = list?.Count ?? 0;
        if (op == "add") index = count;
        if (op != "clear" && (index < 0 || index > count || (op == "removeAt" && index == count)))
            throw Error($"there is no position {index}, the list has {count} items");

        switch (op)
        {
            case "clear" when count > 0:
                _replaced = list;
                _ = GetJsonList(list!);
                ReleaseIds();
                list!.Clear();
                break;

            case "clear":
                break;

            case "removeAt":
                _ = GetJsonList(list!);
                _replaced = list![index];
                list.RemoveAt(index);
                break;

            // the first item says what the values are
            case var _ when count == 0 && part.Name is { } name && (list is not IJsonList || name == "values"):
                if (!TrySetProperty(target, name, JsonDocument.Parse($"[{v.GetRawText()}]").RootElement))
                    throw Error("there is no property with this name");
                break;

            default:
                list!.Insert(index, GetJsonList(list).ReadItem(v));
                break;
        }
    }

    private IJsonList GetJsonList(object list) =>
        list as IJsonList ?? throw Error("this list is not from the JSON, set a new one");

    /// <summary>The parts of "series[0].values[2]".</summary>
    private List<(string? Name, int Index)> ReadPath(JsonElement v)
    {
        var parts = new List<(string?, int)>();

        foreach (var part in ReadString(v).Split('.'))
        {
            var start = part.IndexOf('[');
            var name = start < 0 ? part : part[..start];
            if (name.Length == 0) throw NotAPath();
            parts.Add((name, 0));

            while (start >= 0 && start < part.Length)
            {
                var end = part.IndexOf(']', start);
                if (part[start] != '[' || end < 0 ||
                    !int.TryParse(part.AsSpan(start + 1, end - start - 1), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
                    throw NotAPath();

                parts.Add((null, index));
                start = end + 1;
            }
        }

        return parts;

        JsonChartException NotAPath() => NotA("a path (\"series[0].values[2]\")", v);
    }

    #region ids

    private static bool CanHaveId(object target) => target is IChartElement or IChartLegend or IChartTooltip or IGeoSeries or SourceGenDrawnView;

    private bool CanHaveIds(object target, string name) =>
        target is SourceGenDrawnView && FindType(target).Get(target, name, out var value) && (value is IList || (value is not null && CanHaveId(value)));

    private void AddId(object target, JsonElement v)
    {
        var id = ReadString(v);

        if (_newIds.ContainsKey(id) || (_ids.TryGetValue(id, out var other) && !IsReplaced(other)))
            throw Error($"there is already an object with the id \"{id}\"");

        _newIds.Add(id, target);
    }

    private void SetIds()
    {
        ReleaseIds();
        foreach (var item in _newIds) _ids.Add(item.Key, item.Value);
        _newIds.Clear();
    }

    private void ReleaseIds()
    {
        if (_replaced is null) return;
        foreach (var item in _ids) if (IsReplaced(item.Value)) _ = _ids.Remove(item.Key);
        _replaced = null;
    }

    private bool IsReplaced(object target) =>
        Has(_replaced, target) || (_replaced is IList list && HasAny(list, target));

    private static bool HasAny(IList list, object target)
    {
        foreach (var item in list) if (Has(item, target)) return true;
        return false;
    }

    // the visual of a place of a map can also have an id
    private static bool Has(object? item, object target) =>
        ReferenceEquals(item, target) || (item is GeoVisualElement place && ReferenceEquals(place.Visual, target));

    #endregion
}
