```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,567.7 ns |  73,094.1 ns | 4,006.54 ns | 3,339.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   229.0 ns |   1,870.0 ns |   102.50 ns |   230.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,703.0 ns |  68,519.2 ns | 3,755.77 ns | 2,973.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   261.7 ns |   1,674.2 ns |    91.77 ns |   219.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   255.7 ns |   1,231.7 ns |    67.52 ns |   254.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   249.7 ns |   1,277.1 ns |    70.00 ns |   249.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   256.3 ns |   2,485.5 ns |   136.24 ns |   240.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,898.7 ns |  74,768.3 ns | 4,098.30 ns | 3,032.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 6,244.7 ns | 110,740.2 ns | 6,070.04 ns | 3,127.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 5,628.3 ns | 111,243.4 ns | 6,097.63 ns | 2,503.0 ns |      96 B |
