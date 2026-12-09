```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.498 ns | 0.1817 ns | 0.0100 ns |  0.47 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.367 ns | 3.0102 ns | 0.1650 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.081 ns | 0.3299 ns | 0.0181 ns |  1.32 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.079 ns | 1.2797 ns | 0.0701 ns |  0.95 |    0.03 | 0.0019 |      32 B |        1.33 |
