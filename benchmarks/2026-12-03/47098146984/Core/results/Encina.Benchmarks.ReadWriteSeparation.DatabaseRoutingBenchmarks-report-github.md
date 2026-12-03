```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,450.3 ns | 72,364.59 ns | 3,966.55 ns | 3,447.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   347.0 ns |    649.38 ns |    35.59 ns |   350.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 5,096.3 ns | 71,158.17 ns | 3,900.42 ns | 2,966.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   313.7 ns |    532.00 ns |    29.16 ns |   330.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   320.3 ns |     10.53 ns |     0.58 ns |   320.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   320.7 ns |    650.24 ns |    35.64 ns |   331.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   347.0 ns |    410.79 ns |    22.52 ns |   360.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,872.7 ns | 66,956.78 ns | 3,670.13 ns | 2,906.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,809.3 ns | 65,002.19 ns | 3,562.99 ns | 2,956.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,321.7 ns | 67,434.15 ns | 3,696.29 ns | 2,345.0 ns |      96 B |
