```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                 | Mean       | Error     | StdDev    | Allocated |
|--------------------------------------- |-----------:|----------:|----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 2,487.2 ns | 114.77 ns | 157.09 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   203.4 ns |  36.53 ns |  52.38 ns |         - |
| DatabaseRoutingScope.ForRead()         | 2,177.7 ns | 181.00 ns | 253.74 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   212.8 ns |  37.22 ns |  53.39 ns |         - |
| &#39;Read HasIntent&#39;                       |   202.6 ns |  44.52 ns |  62.42 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   204.7 ns |  23.64 ns |  33.14 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   200.4 ns |  40.23 ns |  56.40 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,330.9 ns | 161.36 ns | 220.87 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 1,998.6 ns | 134.88 ns | 189.09 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 1,345.1 ns | 156.48 ns | 214.20 ns |      96 B |
