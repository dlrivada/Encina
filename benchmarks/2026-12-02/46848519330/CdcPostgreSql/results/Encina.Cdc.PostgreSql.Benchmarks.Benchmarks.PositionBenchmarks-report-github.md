```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.61 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.404 ns | 0.0256 ns | 0.0014 ns |  0.44 |    0.02 |      - |         - |        0.00 |
| CreatePosition   | 5.437 ns | 4.7355 ns | 0.2596 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 5.599 ns | 0.4402 ns | 0.0241 ns |  1.03 |    0.04 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 7.119 ns | 5.2102 ns | 0.2856 ns |  1.31 |    0.07 | 0.0004 |      32 B |        1.33 |
