```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 3.132 ns | 0.0169 ns | 0.0009 ns |  0.39 |      - |         - |        0.00 |
| CreatePosition   | 7.990 ns | 0.7404 ns | 0.0406 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 9.131 ns | 0.2378 ns | 0.0130 ns |  1.14 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 9.948 ns | 0.5901 ns | 0.0323 ns |  1.25 | 0.0004 |      32 B |        1.33 |
