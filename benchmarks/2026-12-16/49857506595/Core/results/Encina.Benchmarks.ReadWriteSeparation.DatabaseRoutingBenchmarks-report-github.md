```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,877.7 ns |  80,552.7 ns | 4,415.36 ns | 3,687.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   260.7 ns |     326.5 ns |    17.90 ns |   271.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 5,093.0 ns |  76,800.8 ns | 4,209.71 ns | 2,855.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   273.3 ns |     421.3 ns |    23.09 ns |   260.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   277.3 ns |     216.1 ns |    11.85 ns |   271.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   274.0 ns |   1,005.4 ns |    55.11 ns |   270.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   361.0 ns |     316.0 ns |    17.32 ns |   351.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 5,159.7 ns |  78,265.4 ns | 4,289.99 ns | 3,016.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 6,031.3 ns |  89,277.3 ns | 4,893.59 ns | 3,627.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 5,981.0 ns | 122,039.7 ns | 6,689.41 ns | 2,174.0 ns |      96 B |
