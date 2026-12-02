```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 6,079.0 ns | 104,553.9 ns | 5,730.95 ns | 3,220.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   239.3 ns |   1,990.2 ns |   109.09 ns |   184.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,684.3 ns |  81,844.4 ns | 4,486.17 ns | 2,493.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   247.3 ns |   1,934.6 ns |   106.04 ns |   304.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   254.3 ns |   1,609.7 ns |    88.23 ns |   227.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   262.7 ns |   1,951.7 ns |   106.98 ns |   246.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   377.0 ns |   2,125.0 ns |   116.48 ns |   434.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,786.0 ns |  79,148.5 ns | 4,338.40 ns | 2,947.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 5,173.3 ns |  69,368.3 ns | 3,802.31 ns | 4,152.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 6,453.0 ns | 167,962.5 ns | 9,206.59 ns | 1,255.0 ns |      96 B |
