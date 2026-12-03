```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,371.7 ns |  81,002.4 ns | 4,440.01 ns | 3,125.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   203.3 ns |   1,294.3 ns |    70.95 ns |   190.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 5,167.7 ns |  77,223.1 ns | 4,232.86 ns | 3,355.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   250.3 ns |   1,387.0 ns |    76.03 ns |   240.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   226.7 ns |   1,344.8 ns |    73.71 ns |   200.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   257.3 ns |   1,027.2 ns |    56.31 ns |   241.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   256.7 ns |   1,724.3 ns |    94.52 ns |   290.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 6,583.0 ns | 131,250.6 ns | 7,194.29 ns | 2,754.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,837.7 ns |  76,042.0 ns | 4,168.12 ns | 2,955.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,242.7 ns |  86,445.7 ns | 4,738.38 ns | 1,532.0 ns |      96 B |
