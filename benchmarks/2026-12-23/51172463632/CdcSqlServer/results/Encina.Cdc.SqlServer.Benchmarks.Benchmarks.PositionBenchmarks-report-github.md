```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.81GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.417 ns | 0.0162 ns | 0.0009 ns |  0.42 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.779 ns | 1.1575 ns | 0.0634 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 6.800 ns | 0.8713 ns | 0.0478 ns |  1.18 |    0.01 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 6.949 ns | 1.2555 ns | 0.0688 ns |  1.20 |    0.02 | 0.0004 |      32 B |        1.33 |
