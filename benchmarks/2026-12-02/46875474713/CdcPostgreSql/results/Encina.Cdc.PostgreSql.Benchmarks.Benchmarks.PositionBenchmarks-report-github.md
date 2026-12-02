```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.512 ns | 0.3154 ns | 0.0173 ns |  0.53 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.776 ns | 2.7593 ns | 0.1512 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.115 ns | 4.1434 ns | 0.2271 ns |  1.28 |    0.05 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.444 ns | 0.4011 ns | 0.0220 ns |  1.35 |    0.04 | 0.0019 |      32 B |        1.33 |
