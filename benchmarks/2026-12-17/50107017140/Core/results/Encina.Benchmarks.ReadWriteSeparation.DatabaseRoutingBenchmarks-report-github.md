```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,543.7 ns | 79,000.2 ns | 4,330.27 ns | 3,215.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   223.7 ns |    458.0 ns |    25.11 ns |   221.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,996.0 ns | 67,149.3 ns | 3,680.68 ns | 3,116.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   274.0 ns |    286.7 ns |    15.72 ns |   271.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   320.3 ns |    310.9 ns |    17.04 ns |   311.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   290.7 ns |    665.4 ns |    36.47 ns |   281.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   264.3 ns |    105.3 ns |     5.77 ns |   261.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 5,089.7 ns | 65,806.6 ns | 3,607.08 ns | 3,216.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,949.3 ns | 67,186.3 ns | 3,682.71 ns | 3,126.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,669.0 ns | 69,789.2 ns | 3,825.38 ns | 2,826.0 ns |      96 B |
