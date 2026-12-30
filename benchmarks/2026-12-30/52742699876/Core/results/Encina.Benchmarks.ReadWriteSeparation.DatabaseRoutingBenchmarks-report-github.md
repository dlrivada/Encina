```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 3,178.0 ns | 53,456.5 ns | 2,930.13 ns | 1,572.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   160.0 ns |    795.2 ns |    43.59 ns |   140.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,288.3 ns | 56,399.8 ns | 3,091.47 ns | 1,823.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   144.0 ns |  1,075.8 ns |    58.97 ns |   121.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   137.0 ns |    449.5 ns |    24.64 ns |   140.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   163.3 ns |    918.2 ns |    50.33 ns |   170.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   140.3 ns |    942.7 ns |    51.68 ns |   111.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,890.7 ns | 53,182.9 ns | 2,915.14 ns | 1,662.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,894.3 ns | 52,788.4 ns | 2,893.51 ns | 1,392.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 2,460.3 ns | 55,738.0 ns | 3,055.19 ns |   921.0 ns |      96 B |
