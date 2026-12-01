```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,239.0 ns |  77,487.3 ns |  4,247.34 ns | 3,007.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   278.7 ns |   1,633.0 ns |     89.51 ns |   250.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 5,580.7 ns |  87,759.0 ns |  4,810.37 ns | 3,589.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   366.3 ns |   3,284.3 ns |    180.02 ns |   363.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   307.7 ns |     844.8 ns |     46.31 ns |   291.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   326.0 ns |   1,153.3 ns |     63.21 ns |   320.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   253.0 ns |   1,529.0 ns |     83.81 ns |   233.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 9,023.0 ns | 212,509.2 ns | 11,648.35 ns | 2,782.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 6,733.7 ns |  88,527.3 ns |  4,852.48 ns | 4,429.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 8,090.7 ns | 208,277.0 ns | 11,416.37 ns | 1,554.0 ns |      96 B |
