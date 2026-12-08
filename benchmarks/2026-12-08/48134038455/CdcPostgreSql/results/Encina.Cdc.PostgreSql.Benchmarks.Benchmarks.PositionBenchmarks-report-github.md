```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.42 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.492 ns | 0.0155 ns | 0.0008 ns |  0.49 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.069 ns | 0.2276 ns | 0.0125 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.371 ns | 2.7125 ns | 0.1487 ns |  1.26 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.593 ns | 0.3077 ns | 0.0169 ns |  1.30 |    0.00 | 0.0019 |      32 B |        1.33 |
