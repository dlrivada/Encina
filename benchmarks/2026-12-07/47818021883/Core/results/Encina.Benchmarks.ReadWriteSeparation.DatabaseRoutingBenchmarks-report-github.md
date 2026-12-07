```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev     | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|-----------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,680.7 ns |  89,572.6 ns | 4,909.8 ns | 3,338.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   258.7 ns |   2,369.7 ns |   129.9 ns |   247.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 5,141.3 ns |  87,704.1 ns | 4,807.4 ns | 2,650.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   320.7 ns |   3,160.7 ns |   173.2 ns |   349.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   285.3 ns |   2,110.1 ns |   115.7 ns |   252.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   269.3 ns |   1,837.6 ns |   100.7 ns |   238.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   270.7 ns |   1,965.3 ns |   107.7 ns |   229.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 7,803.3 ns | 142,450.0 ns | 7,808.2 ns | 4,348.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 7,122.0 ns | 138,417.0 ns | 7,587.1 ns | 3,455.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,740.3 ns |  70,980.7 ns | 3,890.7 ns | 3,003.0 ns |      96 B |
