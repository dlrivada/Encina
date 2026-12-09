```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.490 ns | 0.0148 ns | 0.0008 ns |  0.50 |      - |         - |        0.00 |
| CreatePosition   | 4.949 ns | 0.1905 ns | 0.0104 ns |  1.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.571 ns | 0.3835 ns | 0.0210 ns |  1.33 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.328 ns | 0.0682 ns | 0.0037 ns |  1.08 | 0.0019 |      32 B |        1.33 |
