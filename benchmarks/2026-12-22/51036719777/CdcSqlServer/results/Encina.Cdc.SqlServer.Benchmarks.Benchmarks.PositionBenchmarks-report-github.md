```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.938 ns | 0.0989 ns | 0.0054 ns |  0.46 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.221 ns | 2.3885 ns | 0.1309 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.974 ns | 1.1191 ns | 0.0613 ns |  1.18 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.852 ns | 1.1736 ns | 0.0643 ns |  0.91 |    0.03 | 0.0019 |      32 B |        1.33 |
