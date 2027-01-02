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

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace NativeTests;

/// <summary>
/// An app that only knows the C functions of the library, as the one of any language. The library is used from one thread.
/// </summary>
internal static unsafe class App
{
    private static readonly string s_folder = Path.Combine(AppContext.BaseDirectory, "native");
    private static readonly BlockingCollection<Action> s_work = [];
    private static int s_thread;
    private static volatile bool s_isStopped;

    public static nint Library { get; } = Open();

    /// <summary>The functions that the JSON can name, each one receives the kind, the numbers and the objects.</summary>
    public static Dictionary<string, Func<int, double[], int[], string?>> Functions { get; } = [];

    /// <summary>The messages of the calls that failed.</summary>
    public static List<string> Errors { get; } = [];

    /// <summary>The calls that did not come in the thread of the app.</summary>
    public static int WrongThreads { get; private set; }

    /// <summary>The calls that came while the app was stopped, its functions could not exist.</summary>
    public static int LostCalls { get; private set; }

    /// <summary>The times that the library asked for a frame.</summary>
    public static int Requests { get; private set; }

    /// <summary>Runs an action in the thread of the app.</summary>
    public static T Run<T>(Func<T> action)
    {
        var task = new TaskCompletionSource<T>();
        s_work.Add(() =>
        {
            try { task.SetResult(action()); }
            catch (Exception e) { task.SetException(e); }
        });
        return task.Task.GetAwaiter().GetResult();
    }

    /// <summary>Gives the thread to the app for a while.</summary>
    public static float[] GetLastFrame(int chart)
    {
        float[] last = [];

        for (var quiet = 0; quiet < 25; quiet++)
        {
            if (Run(() => GetFrame(chart)) is { } frame) (last, quiet) = (frame, 0);
            Thread.Sleep(20);
        }

        return last;
    }

    /// <summary>The code of the app goes away, it does not come in the thread of the app.</summary>
    public static void Stop()
    {
        ((delegate* unmanaged<void>)Get("lvc_stop"))();
        s_isStopped = true;
    }

    /// <summary>The app starts again in the same process.</summary>
    public static void Restart() => Run(() => { Start(Library); return true; });

    public static int Load(string json)
    {
        fixed (char* j = json) return ((delegate* unmanaged<char*, int, int>)Get("lvc_load"))(j, json.Length);
    }

    public static void Resize(int chart, float width, float height) =>
        ((delegate* unmanaged<int, float, float, void>)Get("lvc_resize"))(chart, width, height);

    public static void PointerMove(int chart, float x, float y) =>
        ((delegate* unmanaged<int, float, float, void>)Get("lvc_pointer_move"))(chart, x, y);

    public static void PointerDown(int chart, float x, float y) =>
        ((delegate* unmanaged<int, float, float, int, void>)Get("lvc_pointer_down"))(chart, x, y, 0);

    public static void Unload(int chart) => ((delegate* unmanaged<int, void>)Get("lvc_unload"))(chart);

    public static int GetObject(int chart, string? id)
    {
        fixed (char* i = id) return ((delegate* unmanaged<int, char*, int, int>)Get("lvc_get_object"))(chart, i, id?.Length ?? 0);
    }

    public static string? Apply(int chart, string operations)
    {
        int length;
        fixed (char* o = operations)
        {
            var result = ((delegate* unmanaged<int, int, char*, int, int*, char*>)Get("lvc_apply"))(
                chart, GetObject(chart, null), o, operations.Length, &length);
            return result is null ? null : new(result, 0, length);
        }
    }

    public static string? Read(int chart, int target, string name)
    {
        int length;
        fixed (char* n = name)
        {
            var result = ((delegate* unmanaged<int, int, char*, int, int, int*, char*>)Get("lvc_read"))(
                chart, target, n, name.Length, -1, &length);
            return result is null ? null : new(result, 0, length);
        }
    }

    public static void Write(int chart, int target, string name, string value)
    {
        fixed (char* n = name, v = value)
            ((delegate* unmanaged<int, int, char*, int, char*, int, void>)Get("lvc_write"))(chart, target, n, name.Length, v, value.Length);
    }

    public static double[]? ScaleDataToPixels(int chart, double x, double y)
    {
        var pixels = new double[2];
        fixed (double* p = pixels)
            return ((delegate* unmanaged<int, double, double, int, int, double*, int>)Get("lvc_scale_data_to_pixels"))(chart, x, y, 0, 0, p) == 0
                ? null
                : pixels;
    }

    public static int[] GetPointsAt(int chart, float x, float y)
    {
        const string strategy = "automatic", findPointFor = "hoverEvent";
        int count;
        fixed (char* s = strategy, f = findPointFor)
        {
            var points = ((delegate* unmanaged<int, float, float, char*, int, char*, int, int*, int*>)Get("lvc_get_points_at"))(
                chart, x, y, s, strategy.Length, f, findPointFor.Length, &count);
            return new ReadOnlySpan<int>(points, count).ToArray();
        }
    }

    public static float[]? GetFrame(int chart)
    {
        int count;
        var frame = ((delegate* unmanaged<int, int*, float*>)Get("lvc_get_frame"))(chart, &count);
        return frame is null ? null : new ReadOnlySpan<float>(frame, count).ToArray();
    }

    private static nint Get(string name) => NativeLibrary.GetExport(Library, name);

    private static nint Open()
    {
        var file = Path.Combine(s_folder, OperatingSystem.IsWindows() ? "LiveCharts.dll" : OperatingSystem.IsMacOS() ? "LiveCharts.dylib" : "LiveCharts.so");
        if (!File.Exists(file))
            throw new Exception("The library is missing, run: dotnet publish -c Release -o out, in src/LiveChartsCore.Native");

        var library = NativeLibrary.Load(file);

        new Thread(() =>
        {
            s_thread = Environment.CurrentManagedThreadId;

            Start(library);

            foreach (var action in s_work.GetConsumingEnumerable()) action();
        })
        { IsBackground = true }.Start();

        return library;
    }

    private static void Start(nint library)
    {
        // the order is the one of lvc_host
        var host = stackalloc nint[11];
        host[0] = (nint)(delegate* unmanaged[Cdecl]<void>)&Wake;
        host[1] = (nint)(delegate* unmanaged[Cdecl]<int, void>)&RequestFrame;
        host[2] = (nint)(delegate* unmanaged[Cdecl]<char*, int, void>)&SetError;
        host[3] = (nint)(delegate* unmanaged[Cdecl]<void>)&GetDefaultFamily;
        host[4] = (nint)(delegate* unmanaged[Cdecl]<char*, int, int>)&HasFamily;
        host[5] = (nint)(delegate* unmanaged[Cdecl]<char*, int, int, int, double*, void>)&GetMetrics;
        host[6] = (nint)(delegate* unmanaged[Cdecl]<char*, int, int, int, char*, int, int*, int>)&GetAdvances;
        host[7] = (nint)(delegate* unmanaged[Cdecl]<int, char*, int, int>)&FindFunction;
        host[8] = (nint)(delegate* unmanaged[Cdecl]<int, int, double*, int, int*, int, void>)&Call;
        host[9] = (nint)(delegate* unmanaged[Cdecl]<int, char*, int, int, double*, int>)&CallMapping;
        host[10] = (nint)(delegate* unmanaged[Cdecl]<int, double, double>)&CallEasing;
        ((delegate* unmanaged<nint*, void>)NativeLibrary.GetExport(library, "lvc_init"))(host);
        s_isStopped = false;
    }

    private static void SetText(string text)
    {
        fixed (char* t = text) ((delegate* unmanaged<char*, int, void>)Get("lvc_set_text"))(t, text.Length);
    }

    private static void CheckThread()
    {
        if (Environment.CurrentManagedThreadId != s_thread) WrongThreads++;
    }

    // what the library asks to the app, the texts have the same size as the ones of NetFrames.cs

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Wake()
    {
        if (s_isStopped) LostCalls++;
        else s_work.Add(() => ((delegate* unmanaged<void>)Get("lvc_run_pending"))());
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void RequestFrame(int chart)
    {
        CheckThread();
        Requests++;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void SetError(char* message, int length)
    {
        CheckThread();
        Errors.Add(new(message, 0, length));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void GetDefaultFamily() => SetText("Test");

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int HasFamily(char* family, int length) => 1;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void GetMetrics(char* family, int length, int weight, int slant, double* metrics)
    {
        CheckThread();
        (metrics[0], metrics[1], metrics[2], metrics[3]) = (1900, 500, 60, 1450);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int GetAdvances(char* family, int familyLength, int weight, int slant, char* text, int textLength, int* advances)
    {
        CheckThread();
        var count = 0;
        foreach (var rune in new string(text, 0, textLength).EnumerateRunes())
            advances[count++] = 200 + rune.Value % 7 * 20 + (weight > 400 ? 15 : 0);
        return count;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int FindFunction(int chart, char* name, int length) => Functions.Keys.ToList().IndexOf(new(name, 0, length)) + 1;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Call(int function, int kind, double* numbers, int numbersCount, int* objects, int objectsCount)
    {
        CheckThread();
        var result = Functions.Values.ElementAt(function - 1)(
            kind, new ReadOnlySpan<double>(numbers, numbersCount).ToArray(), new ReadOnlySpan<int>(objects, objectsCount).ToArray());
        if (result is not null) SetText(result);
    }

    // the item is { "a": 1, "b": 2 }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int CallMapping(int function, char* model, int length, int index, double* values)
    {
        CheckThread();
        using var json = System.Text.Json.JsonDocument.Parse(new string(model, 0, length));
        (values[0], values[1], values[2]) = (json.RootElement.GetProperty("a").GetDouble(), json.RootElement.GetProperty("b").GetDouble(), 0);
        return 3;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static double CallEasing(int function, double progress) => progress;
}
