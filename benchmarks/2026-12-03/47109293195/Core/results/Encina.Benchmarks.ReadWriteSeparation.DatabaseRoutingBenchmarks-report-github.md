```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |------------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    |  5,651.7 ns |  82,804.2 ns |  4,538.78 ns | 3,352.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    337.0 ns |     885.5 ns |     48.54 ns |   323.0 ns |         - |
| DatabaseRoutingScope.ForRead()         |  5,286.7 ns |  90,542.0 ns |  4,962.91 ns | 2,658.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |    305.0 ns |   2,215.6 ns |    121.45 ns |   293.0 ns |         - |
| &#39;Read HasIntent&#39;                       |    277.7 ns |   1,170.2 ns |     64.14 ns |   250.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |    285.7 ns |   2,403.1 ns |    131.72 ns |   236.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |    345.3 ns |   1,794.0 ns |     98.34 ns |   364.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        |  5,229.7 ns |  92,864.9 ns |  5,090.24 ns | 2,988.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   |  5,221.7 ns |  85,531.9 ns |  4,688.29 ns | 3,261.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 14,584.0 ns | 414,614.3 ns | 22,726.41 ns | 1,758.0 ns |      96 B |
