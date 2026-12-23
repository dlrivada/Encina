```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,253.0 ns | 66,032.0 ns | 3,619.44 ns | 2,614.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   150.3 ns |    493.0 ns |    27.02 ns |   140.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,852.3 ns | 64,126.4 ns | 3,514.99 ns | 2,173.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   160.0 ns |    795.2 ns |    43.59 ns |   180.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   173.3 ns |    690.7 ns |    37.86 ns |   190.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   173.7 ns |    387.2 ns |    21.22 ns |   180.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   177.3 ns |    216.1 ns |    11.85 ns |   171.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 3,665.0 ns | 62,061.4 ns | 3,401.79 ns | 1,812.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 3,882.7 ns | 64,286.4 ns | 3,523.76 ns | 2,203.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,191.7 ns | 62,393.4 ns | 3,419.99 ns | 1,462.0 ns |      96 B |
