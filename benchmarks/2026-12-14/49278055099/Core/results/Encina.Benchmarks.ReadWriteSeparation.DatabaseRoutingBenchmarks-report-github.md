```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median      | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|------------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 3,134.7 ns | 57,804.6 ns | 3,168.47 ns | 1,813.00 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   156.7 ns |  1,872.4 ns |   102.63 ns |   130.00 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,178.0 ns | 59,662.9 ns | 3,270.33 ns | 1,672.00 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   137.0 ns |    909.8 ns |    49.87 ns |   130.00 ns |         - |
| &#39;Read HasIntent&#39;                       |   143.3 ns |    759.5 ns |    41.63 ns |   130.00 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   140.3 ns |  1,025.6 ns |    56.22 ns |   130.00 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   130.0 ns |  1,740.3 ns |    95.39 ns |    80.00 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 3,205.0 ns | 55,111.7 ns | 3,020.86 ns | 2,013.00 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 3,058.0 ns | 59,242.6 ns | 3,247.28 ns | 1,723.00 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 2,513.7 ns | 55,830.2 ns | 3,060.24 ns |   961.00 ns |      96 B |
