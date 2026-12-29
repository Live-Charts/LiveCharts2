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

using System.Collections.ObjectModel;
using System.Text.Json;

namespace LiveChartsCore.Json;

/// <summary>A list that was created from a JSON.</summary>
internal interface IJsonList
{
    /// <summary>Reads one more item, of the same type as the others.</summary>
    object? ReadItem(JsonElement v);
}

/// <summary>
/// A list that was created from a JSON, it knows how to read the items that are added later.
/// </summary>
/// <param name="reader">The reader.</param>
/// <param name="read">Reads an item.</param>
internal sealed class JsonList<T>(JsonReader reader, Func<JsonReader, JsonElement, T> read) : ObservableCollection<T>, IJsonList
{
    object? IJsonList.ReadItem(JsonElement v) => read(reader, v);
}
