```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.61 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.418 ns | 0.0250 ns | 0.0014 ns |  0.42 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.700 ns | 1.0523 ns | 0.0577 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 6.404 ns | 1.7977 ns | 0.0985 ns |  1.12 |    0.02 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 7.167 ns | 1.4790 ns | 0.0811 ns |  1.26 |    0.02 | 0.0004 |      32 B |        1.33 |
