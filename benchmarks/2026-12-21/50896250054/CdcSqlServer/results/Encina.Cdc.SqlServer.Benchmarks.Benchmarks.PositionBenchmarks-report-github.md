```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.03 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 3.212 ns | 0.0241 ns | 0.0013 ns |  0.49 |      - |         - |        0.00 |
| CreatePosition   | 6.491 ns | 0.8893 ns | 0.0487 ns |  1.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 8.601 ns | 0.2576 ns | 0.0141 ns |  1.33 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.621 ns | 1.6578 ns | 0.0909 ns |  1.02 | 0.0019 |      32 B |        1.33 |
