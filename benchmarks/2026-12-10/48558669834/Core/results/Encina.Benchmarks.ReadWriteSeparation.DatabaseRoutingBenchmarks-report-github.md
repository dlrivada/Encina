```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.38GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median      | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|------------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 3,058.3 ns | 55,064.3 ns | 3,018.26 ns | 1,813.00 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   113.7 ns |  1,178.1 ns |    64.58 ns |   110.00 ns |         - |
| DatabaseRoutingScope.ForRead()         | 2,727.3 ns | 55,121.0 ns | 3,021.37 ns | 1,281.00 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   197.0 ns |  2,148.3 ns |   117.76 ns |   150.00 ns |         - |
| &#39;Read HasIntent&#39;                       |   100.0 ns |  1,109.7 ns |    60.83 ns |    70.00 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   116.7 ns |    918.2 ns |    50.33 ns |   110.00 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   113.3 ns |    899.9 ns |    49.33 ns |    90.00 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,647.3 ns | 56,899.4 ns | 3,118.85 ns | 1,182.00 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,490.7 ns | 50,790.6 ns | 2,784.00 ns | 1,172.00 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 2,553.3 ns | 42,907.7 ns | 2,351.92 ns | 1,572.00 ns |      96 B |
