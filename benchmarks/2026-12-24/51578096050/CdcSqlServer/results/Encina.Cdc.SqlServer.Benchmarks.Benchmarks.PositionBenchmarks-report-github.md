```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.494 ns | 0.0471 ns | 0.0026 ns |  0.52 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.751 ns | 1.2862 ns | 0.0705 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.544 ns | 0.4821 ns | 0.0264 ns |  1.38 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.228 ns | 2.9595 ns | 0.1622 ns |  1.10 |    0.03 | 0.0019 |      32 B |        1.33 |
