```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median      | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|------------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 3,165.0 ns | 53,727.4 ns | 2,944.98 ns | 2,164.00 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   147.0 ns |  1,552.0 ns |    85.07 ns |   151.00 ns |         - |
| DatabaseRoutingScope.ForRead()         | 2,583.3 ns | 50,132.0 ns | 2,747.90 ns | 1,301.00 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   136.7 ns |  1,799.9 ns |    98.66 ns |    90.00 ns |         - |
| &#39;Read HasIntent&#39;                       |   160.3 ns |  2,066.5 ns |   113.27 ns |   100.00 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   156.7 ns |  1,635.2 ns |    89.63 ns |   110.00 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   197.0 ns |    521.5 ns |    28.58 ns |   181.00 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,620.7 ns | 54,144.4 ns | 2,967.84 ns | 1,122.00 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,904.7 ns | 59,835.9 ns | 3,279.81 ns | 1,512.00 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 2,046.7 ns | 48,421.3 ns | 2,654.14 ns |   641.00 ns |      96 B |
