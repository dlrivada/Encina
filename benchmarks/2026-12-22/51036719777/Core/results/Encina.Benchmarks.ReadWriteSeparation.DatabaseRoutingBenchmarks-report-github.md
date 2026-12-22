```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,296.3 ns | 82,998.7 ns | 4,549.44 ns | 3,140.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   243.0 ns |  1,156.3 ns |    63.38 ns |   235.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,888.3 ns | 86,349.2 ns | 4,733.09 ns | 2,705.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   248.7 ns |    751.4 ns |    41.19 ns |   229.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   207.7 ns |    748.7 ns |    41.04 ns |   200.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   292.7 ns |    896.4 ns |    49.14 ns |   311.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   265.0 ns |    265.0 ns |    14.53 ns |   266.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,777.3 ns | 85,489.5 ns | 4,685.97 ns | 2,647.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,882.3 ns | 82,482.9 ns | 4,521.16 ns | 2,525.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,146.7 ns | 83,431.7 ns | 4,573.17 ns | 1,862.0 ns |      96 B |
