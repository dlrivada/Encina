```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                 | Mean       | Error     | StdDev    | Allocated |
|--------------------------------------- |-----------:|----------:|----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 2,057.1 ns | 112.81 ns | 158.14 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   113.9 ns |   8.63 ns |  12.09 ns |         - |
| DatabaseRoutingScope.ForRead()         | 1,553.3 ns | 149.45 ns | 214.34 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   131.0 ns |  31.40 ns |  44.02 ns |         - |
| &#39;Read HasIntent&#39;                       |   170.2 ns |  24.92 ns |  36.53 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   132.9 ns |  19.84 ns |  27.81 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   152.8 ns |  25.22 ns |  36.16 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 1,609.8 ns | 153.49 ns | 220.13 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 1,627.8 ns | 144.00 ns | 206.52 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 1,071.1 ns | 103.77 ns | 142.05 ns |      96 B |
