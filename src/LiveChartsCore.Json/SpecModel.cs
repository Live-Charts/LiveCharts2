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

using System.Text.Json;
using LiveChartsCore.Kernel;

namespace LiveChartsCore.Json;

/// <summary>
/// An object of the user in the "values" of a series, its class does not exist in C#, so it is a dictionary:
/// <code>(double)model["people"]</code>
/// Its values are <see cref="double"/>, <see cref="string"/>, <see cref="bool"/>, <see cref="SpecModel"/>, or arrays of them.
/// </summary>
/// <remarks>
/// It is a <see cref="IChartEntity"/>, then the shape of a point follows its object when the list changes its order.
/// </remarks>
public sealed class SpecModel : Dictionary<string, object?>, IChartEntity
{
    private readonly Func<object?, int, Coordinate>? _mapping;

    internal SpecModel(JsonElement v, Func<object?, int, Coordinate>? mapping = null)
    {
        foreach (var property in v.EnumerateObject()) this[property.Name] = Read(property.Value);

        _mapping = mapping;
        MetaData = new(SetCoordinate);
        SetCoordinate(0);
    }

    /// <inheritdoc cref="IChartEntity.MetaData"/>
    public ChartEntityMetaData? MetaData { get; set; }

    /// <inheritdoc cref="IChartEntity.Coordinate"/>
    public Coordinate Coordinate { get; private set; } = Coordinate.Empty;

    private void SetCoordinate(int index) => Coordinate = _mapping?.Invoke(this, index) ?? Coordinate.Empty;

    private static object? Read(JsonElement v)
    {
        switch (v.ValueKind)
        {
            case JsonValueKind.Number: return v.GetDouble();
            case JsonValueKind.String: return v.GetString();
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
}
