```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                 | Mean       | Error     | StdDev    | Median     | Allocated |
|--------------------------------------- |-----------:|----------:|----------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,075.8 ns |  91.89 ns | 131.79 ns | 4,092.5 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   170.1 ns |  17.28 ns |  25.32 ns |   169.5 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,536.2 ns |  42.09 ns |  57.61 ns | 3,532.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   209.1 ns |  16.93 ns |  24.28 ns |   205.5 ns |         - |
| &#39;Read HasIntent&#39;                       |   205.4 ns |  16.10 ns |  23.09 ns |   210.5 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   280.7 ns | 103.30 ns | 148.15 ns |   230.8 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   210.8 ns |  14.87 ns |  21.79 ns |   210.5 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 3,743.7 ns | 201.68 ns | 289.24 ns | 3,587.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 3,757.8 ns | 233.84 ns | 342.76 ns | 3,586.5 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 2,250.1 ns |  48.72 ns |  69.88 ns | 2,264.5 ns |      96 B |
