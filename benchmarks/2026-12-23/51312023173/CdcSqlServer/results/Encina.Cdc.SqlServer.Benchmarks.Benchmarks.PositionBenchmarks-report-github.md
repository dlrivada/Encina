```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.402 ns | 0.0456 ns | 0.0025 ns |  0.42 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.736 ns | 2.1082 ns | 0.1156 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 6.193 ns | 2.1095 ns | 0.1156 ns |  1.08 |    0.03 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 6.705 ns | 4.8969 ns | 0.2684 ns |  1.17 |    0.05 | 0.0004 |      32 B |        1.33 |
