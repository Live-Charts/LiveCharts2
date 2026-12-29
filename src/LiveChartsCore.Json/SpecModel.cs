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
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using LiveChartsCore.Kernel;

namespace LiveChartsCore.Json;

/// <summary>
/// An object of the user in the "values" of a series, its class does not exist in C#, so it is a dictionary:
/// <code>
/// var people = (double)model["people"];
/// model["people"] = 38; // and the chart updates
/// </code>
/// Its values are <see cref="double"/>, <see cref="string"/>, <see cref="bool"/>, <see cref="SpecModel"/>, or arrays of them.
/// </summary>
/// <remarks>
/// It is a <see cref="IChartEntity"/>, then the shape of a point follows its object when the list changes its order.
/// </remarks>
public sealed class SpecModel : IReadOnlyDictionary<string, object?>, IChartEntity, INotifyPropertyChanged
{
    private readonly Func<object?, int, Coordinate>? _mapping;
    private Dictionary<string, object?> _values = [];
    private SpecModel? _parent;

    internal SpecModel(JsonElement v, Func<object?, int, Coordinate>? mapping = null)
    {
        foreach (var property in v.EnumerateObject()) _values[property.Name] = Own(Read(property.Value));

        _mapping = mapping;
        MetaData = new(SetCoordinate);
        SetCoordinate(0);
    }

    /// <inheritdoc cref="INotifyPropertyChanged.PropertyChanged"/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets a value, the chart updates when it changes.</summary>
    /// <param name="key">The name of the value.</param>
    public object? this[string key]
    {
        get => _values[key];
        set
        {
            var had = _values.TryGetValue(key, out var old);

            _values[key] = Own(value is int or long or float or decimal
                ? Convert.ToDouble(value, CultureInfo.InvariantCulture)
                : value);

            try
            {
                OnChanged(key);
            }
            catch (JsonChartException)
            {
                // the mapping needs a number
                if (had) _values[key] = old; else _ = _values.Remove(key);
                throw;
            }
        }
    }

    /// <inheritdoc cref="IReadOnlyDictionary{TKey, TValue}.Keys"/>
    public IEnumerable<string> Keys => _values.Keys;

    /// <inheritdoc cref="IReadOnlyDictionary{TKey, TValue}.Values"/>
    public IEnumerable<object?> Values => _values.Values;

    /// <inheritdoc cref="IReadOnlyCollection{T}.Count"/>
    public int Count => _values.Count;

    /// <inheritdoc cref="IChartEntity.MetaData"/>
    public ChartEntityMetaData? MetaData { get; set; }

    /// <inheritdoc cref="IChartEntity.Coordinate"/>
    public Coordinate Coordinate { get; private set; } = Coordinate.Empty;

    /// <inheritdoc cref="IReadOnlyDictionary{TKey, TValue}.ContainsKey(TKey)"/>
    public bool ContainsKey(string key) => _values.ContainsKey(key);

    /// <inheritdoc cref="IReadOnlyDictionary{TKey, TValue}.TryGetValue(TKey, out TValue)"/>
    public bool TryGetValue(string key, [MaybeNullWhen(false)] out object? value) => _values.TryGetValue(key, out value);

    /// <inheritdoc cref="IEnumerable{T}.GetEnumerator"/>
    public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => _values.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Takes the values of other object, that is not used anymore.</summary>
    internal void TakeValues(SpecModel other)
    {
        _values = other._values;
        foreach (var value in _values.Values) _ = Own(value);
        OnChanged(null);
    }

    internal static object? Read(JsonElement v)
    {
        switch (v.ValueKind)
        {
            case JsonValueKind.Number: return v.GetDouble();
            case JsonValueKind.String:
                var text = v.GetString()!;
                return JsonReader.IsMarked(text) && JsonReader.TryParseDate(text, out var date) ? date : text;
            case JsonValueKind.True: return true;
            case JsonValueKind.False: return false;
            case JsonValueKind.Object: return new SpecModel(v);
            case JsonValueKind.Array:
                var array = new object?[v.GetArrayLength()];
                var i = 0;
                foreach (var item in v.EnumerateArray()) array[i++] = Read(item);
                return array;
            default: return null;
        }
    }

    // the mapping can use a value of an inner object, "model.address.people"
    private object? Own(object? value)
    {
        if (value is SpecModel inner) inner._parent = this;
        return value;
    }

    private void OnChanged(string? key)
    {
        SetCoordinate(MetaData?.EntityIndex ?? 0);
        _parent?.OnChanged(null);
        PropertyChanged?.Invoke(this, new(key));
    }

    private void SetCoordinate(int index) => Coordinate = _mapping?.Invoke(this, index) ?? Coordinate.Empty;
}
