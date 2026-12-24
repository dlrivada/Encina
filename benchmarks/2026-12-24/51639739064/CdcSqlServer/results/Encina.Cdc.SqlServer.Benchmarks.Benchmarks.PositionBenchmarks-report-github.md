```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.729 ns | 0.4235 ns | 0.0232 ns |  0.54 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.098 ns | 1.6618 ns | 0.0911 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 7.592 ns | 3.0650 ns | 0.1680 ns |  1.49 |    0.04 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 5.664 ns | 0.2617 ns | 0.0143 ns |  1.11 |    0.02 | 0.0004 |      32 B |        1.33 |
