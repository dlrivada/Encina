```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,403.3 ns |  62,443.1 ns | 3,422.72 ns | 2,574.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   217.3 ns |   3,455.7 ns |   189.42 ns |   151.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,259.7 ns |  69,584.8 ns | 3,814.18 ns | 2,524.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   203.7 ns |   1,734.6 ns |    95.08 ns |   170.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   203.3 ns |   1,369.3 ns |    75.06 ns |   160.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   170.7 ns |     489.6 ns |    26.84 ns |   161.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   214.3 ns |   1,863.5 ns |   102.14 ns |   171.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,022.3 ns |  60,342.3 ns | 3,307.56 ns | 2,364.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 6,362.7 ns | 127,220.6 ns | 6,973.39 ns | 2,554.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,482.0 ns |  68,090.9 ns | 3,732.29 ns | 1,582.0 ns |      96 B |
