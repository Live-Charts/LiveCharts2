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

using System.Runtime.InteropServices;

namespace LiveChartsCore.Native;

/// <summary>
/// The memory of the last result, the app reads it before its next call, so nobody has to release it.
/// </summary>
internal static unsafe class Results
{
    private static void* s_memory;
    private static nuint s_size;

    /// <summary>Copies some items where the app can read them.</summary>
    /// <param name="items">The items.</param>
    /// <param name="length">The address where the app reads how many they are.</param>
    /// <returns>The address of the first one, it is never null.</returns>
    public static T* Write<T>(ReadOnlySpan<T> items, int* length)
        where T : unmanaged
    {
        var size = (nuint)items.Length * (nuint)sizeof(T);

        if (size > s_size || s_memory is null)
        {
            s_size = Math.Max(size, 4096);
            s_memory = NativeMemory.Realloc(s_memory, s_size);
        }

        items.CopyTo(new(s_memory, items.Length));
        *length = items.Length;
        return (T*)s_memory;
    }

    /// <summary>The same for a text, null when there is none.</summary>
    public static char* Write(string? text, int* length)
    {
        *length = 0;
        return text is null ? null : Write(text.AsSpan(), length);
    }
}
