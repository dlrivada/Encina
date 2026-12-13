```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                 | Mean      | Error      | StdDev    | Median    | Allocated |
|--------------------------------------- |----------:|-----------:|----------:|----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 788.19 ns | 120.797 ns | 165.35 ns | 806.50 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |  56.12 ns |   9.703 ns |  12.95 ns |  60.00 ns |         - |
| DatabaseRoutingScope.ForRead()         | 654.88 ns |  80.647 ns | 110.39 ns | 651.00 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |  71.59 ns |  18.259 ns |  25.60 ns |  70.00 ns |         - |
| &#39;Read HasIntent&#39;                       |  83.23 ns |  17.035 ns |  23.32 ns |  70.00 ns |         - |
| &#39;Read IsReadIntent&#39;                    |  84.27 ns |  21.308 ns |  29.17 ns |  75.00 ns |         - |
| &#39;Read IsWriteIntent&#39;                   | 125.59 ns |  22.932 ns |  33.61 ns | 120.00 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 539.31 ns | 100.015 ns | 136.90 ns | 505.50 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 579.38 ns | 102.676 ns | 140.54 ns | 545.50 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 392.04 ns |  68.061 ns |  93.16 ns | 365.00 ns |      96 B |
