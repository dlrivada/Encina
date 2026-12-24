```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.407 ns | 0.0637 ns | 0.0035 ns |  0.40 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.989 ns | 1.7603 ns | 0.0965 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 7.597 ns | 0.7900 ns | 0.0433 ns |  1.27 |    0.02 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 8.314 ns | 3.2189 ns | 0.1764 ns |  1.39 |    0.03 | 0.0004 |      32 B |        1.33 |
