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

#if NET

using System.Linq;
using System.Reflection;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.OtherTests;

// The build already fails on LINQ (RS0030), but not on the calls the compiler adds: [.. items] is
// Enumerable.ToArray when items is an IEnumerable<T> and the result an array.
[TestClass]
public class NoLinqInTheEngine
{
    [TestMethod]
    public void LiveChartsCoreDoesNotUseLinq() => AssertDoesNotUseLinq(typeof(Chart).Assembly);

    [TestMethod]
    public void LiveChartsSkiaSharpViewDoesNotUseLinq() => AssertDoesNotUseLinq(typeof(LineSeries<>).Assembly);

    private static void AssertDoesNotUseLinq(Assembly assembly) =>
        Assert.IsFalse(
            assembly.GetReferencedAssemblies().Any(x => x.Name == "System.Linq"),
            $"{assembly.GetName().Name} uses LINQ. If the build does not fail with RS0030, look for a new [.. items] " +
            "where items is an IEnumerable<T>. See \"No LINQ in the engine\" in CONTRIBUTING.md.");
}

#endif
