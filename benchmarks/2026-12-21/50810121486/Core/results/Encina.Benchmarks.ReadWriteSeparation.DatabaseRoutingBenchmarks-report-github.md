```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 2,920.7 ns | 49,763.4 ns | 2,727.70 ns | 1,862.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   116.7 ns |    640.7 ns |    35.12 ns |   120.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,769.0 ns | 86,664.6 ns | 4,750.38 ns | 1,322.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   123.7 ns |    756.7 ns |    41.48 ns |   111.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   120.0 ns |  1,094.6 ns |    60.00 ns |   120.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   127.0 ns |    938.6 ns |    51.45 ns |   141.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   140.3 ns |    791.1 ns |    43.36 ns |   121.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,790.3 ns | 57,716.5 ns | 3,163.64 ns | 1,121.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,674.0 ns | 53,841.0 ns | 2,951.20 ns | 1,322.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 2,357.0 ns | 53,564.7 ns | 2,936.06 ns |   871.0 ns |      96 B |
