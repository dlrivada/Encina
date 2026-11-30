```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev      | Median      | Allocated |
|--------------------------------------- |------------:|-------------:|------------:|------------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 3,393.17 ns |  5,468.26 ns |   299.73 ns | 3,529.50 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    41.17 ns |    526.65 ns |    28.87 ns |    24.50 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,045.33 ns |  6,641.83 ns |   364.06 ns | 3,159.00 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   854.50 ns | 20,150.69 ns | 1,104.53 ns |   330.50 ns |         - |
| &#39;Read HasIntent&#39;                       |    90.67 ns |    912.25 ns |    50.00 ns |    90.00 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   229.83 ns |  3,961.47 ns |   217.14 ns |   109.50 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   741.67 ns | 18,981.38 ns | 1,040.43 ns |   151.00 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,814.33 ns |  2,464.61 ns |   135.09 ns | 2,774.00 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,921.00 ns |  4,753.78 ns |   260.57 ns | 2,914.00 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 1,844.17 ns |  4,979.04 ns |   272.92 ns | 1,706.50 ns |      96 B |
