```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 2,837.3 ns | 50,116.0 ns | 2,747.03 ns | 1,572.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   133.7 ns |    450.7 ns |    24.70 ns |   130.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 2,624.3 ns | 51,666.4 ns | 2,832.01 ns | 1,272.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   140.3 ns |  1,197.8 ns |    65.65 ns |   151.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   180.0 ns |    182.4 ns |    10.00 ns |   180.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   120.0 ns |    657.8 ns |    36.06 ns |   110.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   124.0 ns |  1,272.8 ns |    69.76 ns |   131.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,490.3 ns | 47,104.3 ns | 2,581.95 ns | 1,462.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,951.0 ns | 56,463.0 ns | 3,094.93 ns | 1,342.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 2,230.3 ns | 53,929.5 ns | 2,956.06 ns |   681.0 ns |      96 B |
