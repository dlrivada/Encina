```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.46GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.36 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,794.3 ns | 77,925.8 ns | 4,271.37 ns | 2,434.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   210.3 ns |    791.1 ns |    43.36 ns |   191.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,523.3 ns | 66,442.8 ns | 3,641.95 ns | 3,195.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   170.3 ns |    479.3 ns |    26.27 ns |   161.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   153.7 ns |    745.6 ns |    40.87 ns |   160.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   140.3 ns |  1,195.0 ns |    65.50 ns |   131.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   186.7 ns |    918.2 ns |    50.33 ns |   180.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,220.0 ns | 63,990.6 ns | 3,507.54 ns | 2,614.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,259.7 ns | 69,135.8 ns | 3,789.57 ns | 2,364.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,942.7 ns | 71,009.4 ns | 3,892.26 ns | 1,863.0 ns |      96 B |
