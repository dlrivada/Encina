```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev      | Median      | Allocated |
|--------------------------------------- |------------:|-------------:|------------:|------------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 1,993.00 ns | 18,730.65 ns | 1,026.69 ns | 1,732.00 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    89.50 ns |  1,448.05 ns |    79.37 ns |    59.50 ns |         - |
| DatabaseRoutingScope.ForRead()         | 1,535.67 ns | 16,432.34 ns |   900.71 ns | 1,322.00 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   524.33 ns | 14,998.47 ns |   822.12 ns |    80.00 ns |         - |
| &#39;Read HasIntent&#39;                       |   488.50 ns | 13,558.76 ns |   743.20 ns |    74.50 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   124.00 ns |  1,187.52 ns |    65.09 ns |   120.00 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   107.33 ns |  1,490.00 ns |    81.67 ns |    70.00 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 1,944.67 ns | 21,374.03 ns | 1,171.58 ns | 1,517.00 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 1,626.83 ns | 17,791.44 ns |   975.21 ns | 1,226.50 ns |     392 B |
| DatabaseRoutingContext.Clear()         |   941.33 ns | 11,852.56 ns |   649.68 ns |   791.00 ns |      96 B |
