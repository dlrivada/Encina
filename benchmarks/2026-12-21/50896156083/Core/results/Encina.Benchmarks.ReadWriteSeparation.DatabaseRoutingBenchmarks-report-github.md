```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |------------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 14,356.3 ns | 357,316.2 ns | 19,585.70 ns | 3,572.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    186.7 ns |   1,662.5 ns |     91.13 ns |   199.0 ns |         - |
| DatabaseRoutingScope.ForRead()         |  5,372.7 ns |  92,661.1 ns |  5,079.07 ns | 2,945.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |    195.7 ns |     607.4 ns |     33.29 ns |   179.0 ns |         - |
| &#39;Read HasIntent&#39;                       |    261.3 ns |   2,041.4 ns |    111.89 ns |   241.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |    198.7 ns |   1,184.6 ns |     64.93 ns |   186.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |    369.0 ns |   2,169.2 ns |    118.90 ns |   348.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        |  5,804.7 ns |  89,857.4 ns |  4,925.39 ns | 3,813.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   |  5,215.3 ns |  86,856.6 ns |  4,760.90 ns | 2,810.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         |  6,041.3 ns | 139,198.0 ns |  7,629.91 ns | 2,141.0 ns |      96 B |
