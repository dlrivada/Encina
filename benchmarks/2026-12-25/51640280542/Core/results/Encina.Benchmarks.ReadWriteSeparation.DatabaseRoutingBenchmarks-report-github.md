```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.41GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 2,861.3 ns |  48,716.7 ns |  2,670.32 ns | 1,743.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   120.0 ns |   1,277.1 ns |     70.00 ns |   150.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 2,350.3 ns |  48,913.9 ns |  2,681.13 ns | 1,002.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   167.3 ns |   1,427.3 ns |     78.23 ns |   191.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   126.7 ns |   1,344.8 ns |     73.71 ns |   100.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   150.0 ns |     482.7 ns |     26.46 ns |   140.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   190.3 ns |     953.3 ns |     52.25 ns |   220.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,827.3 ns |  53,118.7 ns |  2,911.61 ns | 1,552.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 6,903.7 ns | 182,939.0 ns | 10,027.50 ns | 1,622.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 1,913.0 ns |  44,970.9 ns |  2,465.01 ns |   591.0 ns |      96 B |
