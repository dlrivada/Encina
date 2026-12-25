```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.621 ns | 0.1294 ns | 0.0071 ns |  0.48 |      - |         - |        0.00 |
| CreatePosition   | 5.473 ns | 0.4093 ns | 0.0224 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 6.634 ns | 0.0816 ns | 0.0045 ns |  1.21 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 5.440 ns | 0.5952 ns | 0.0326 ns |  0.99 | 0.0004 |      32 B |        1.33 |
