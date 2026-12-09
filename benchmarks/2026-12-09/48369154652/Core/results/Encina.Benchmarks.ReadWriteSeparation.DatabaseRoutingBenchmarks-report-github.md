```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,292.7 ns | 65,731.01 ns | 3,602.94 ns | 3,536.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   287.3 ns |  1,492.24 ns |    81.79 ns |   251.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,752.0 ns | 71,673.85 ns | 3,928.69 ns | 2,584.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   250.7 ns |    182.74 ns |    10.02 ns |   250.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   294.0 ns |  1,075.76 ns |    58.97 ns |   271.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   263.7 ns |    387.15 ns |    21.22 ns |   270.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   280.7 ns |     10.53 ns |     0.58 ns |   281.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,892.7 ns | 63,901.84 ns | 3,502.68 ns | 2,906.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,926.0 ns | 66,872.14 ns | 3,665.49 ns | 3,086.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,659.0 ns | 65,220.70 ns | 3,574.97 ns | 2,605.0 ns |      96 B |
