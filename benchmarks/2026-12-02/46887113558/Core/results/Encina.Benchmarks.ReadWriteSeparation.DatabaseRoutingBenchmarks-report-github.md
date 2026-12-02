```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,406.7 ns |  66,210.5 ns | 3,629.22 ns | 2,714.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   233.7 ns |     697.2 ns |    38.21 ns |   250.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 5,265.0 ns | 110,445.8 ns | 6,053.91 ns | 2,033.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   180.0 ns |     836.0 ns |    45.83 ns |   190.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   211.0 ns |     729.7 ns |    40.00 ns |   211.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   213.7 ns |     582.8 ns |    31.94 ns |   201.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   341.0 ns |   3,495.0 ns |   191.57 ns |   251.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,309.7 ns |  69,434.3 ns | 3,805.93 ns | 2,654.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,206.7 ns |  61,933.1 ns | 3,394.76 ns | 2,394.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,601.7 ns |  65,012.2 ns | 3,563.54 ns | 1,953.0 ns |      96 B |
