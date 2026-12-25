```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                 | Mean       | Error     | StdDev    | Median     | Allocated |
|--------------------------------------- |-----------:|----------:|----------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 2,882.4 ns | 137.89 ns | 193.30 ns | 2,855.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   272.9 ns |  18.56 ns |  27.21 ns |   271.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 2,502.1 ns | 120.63 ns | 161.03 ns | 2,475.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   266.3 ns |  28.19 ns |  40.43 ns |   270.5 ns |         - |
| &#39;Read HasIntent&#39;                       |   293.5 ns |  21.05 ns |  30.19 ns |   290.5 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   261.6 ns |  18.04 ns |  25.28 ns |   261.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   316.0 ns |  39.03 ns |  58.43 ns |   345.5 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,320.7 ns | 104.21 ns | 142.65 ns | 2,324.5 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,482.3 ns | 116.39 ns | 163.16 ns | 2,425.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 1,624.8 ns |  88.92 ns | 124.65 ns | 1,653.0 ns |      96 B |
